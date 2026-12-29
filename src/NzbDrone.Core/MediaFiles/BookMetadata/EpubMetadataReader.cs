using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles.BookMetadata
{
    public interface IEpubMetadataReader
    {
        BookMetadataModel Read(Stream stream);
    }

    public class EpubMetadataReader : IEpubMetadataReader
    {
        private const long MaxXmlEntryBytes = 256 * 1024;

        private static readonly Regex TagRegex = new(@"<[^<>]*>", RegexOptions.Compiled);
        private static readonly Regex IsbnRegex = new(@"(?:ISBN(?:[- ]?1[03](?![0-9]))?[:\s]*(?<isbn>(?:[0-9][- ]?){12}[0-9]|(?:[0-9][- ]?){9}[0-9X])|(?<!\w|[0-9]-)(?<isbn>(?:[0-9][- ]?){12}[0-9]))(?!\w|-[0-9X])", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex IsbnPageRegex = new(@"(?:copyright|colophon|title).*\.x?html$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly Logger _logger;

        public EpubMetadataReader(Logger logger)
        {
            _logger = logger;
        }

        public BookMetadataModel Read(Stream stream)
        {
            var model = new BookMetadataModel();

            try
            {
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read, true);

                if (archive.Entries.Count > ArchiveLimits.MaxEntries)
                {
                    return model;
                }

                var container = ReadXml(archive, "META-INF/container.xml");
                var opfPath = container?.Descendants().FirstOrDefault(e => e.Name.LocalName == "rootfile")?.Attribute("full-path")?.Value;
                var package = opfPath.IsNullOrWhiteSpace() ? null : ReadXml(archive, opfPath);
                var metadata = package?.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata");

                if (metadata == null)
                {
                    return model;
                }

                Populate(model, metadata);

                model.Isbn ??= FindIsbn(metadata.Elements().FirstOrDefault(e => e.Name.LocalName == "description")?.Value) ?? FindPageIsbn(archive);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read EPUB metadata");
                return new BookMetadataModel();
            }

            return model;
        }

        private static void Populate(BookMetadataModel model, XElement metadata)
        {
            var elements = metadata.Elements().ToList();

            model.Title = BookMetadataModel.Value(elements.FirstOrDefault(e => e.Name.LocalName == "title")?.Value);
            model.Publisher = BookMetadataModel.Value(elements.FirstOrDefault(e => e.Name.LocalName == "publisher")?.Value);
            model.Language = BookMetadataModel.Value(elements.FirstOrDefault(e => e.Name.LocalName == "language")?.Value);
            model.SetDate(elements.FirstOrDefault(e => e.Name.LocalName == "date")?.Value);

            elements.Where(e => e.Name.LocalName == "creator").ToList().ForEach(e => model.AddAuthor(e.Value));
            elements.Where(e => e.Name.LocalName == "identifier").ToList().ForEach(e => model.SetIsbn(e.Value));

            var metas = elements.Where(e => e.Name.LocalName == "meta").ToList();

            model.Series = BookMetadataModel.Value(Meta(metas, "calibre:series"));
            model.SeriesIndex = BookMetadataModel.Value(Meta(metas, "calibre:series_index"));

            var collections = metas.Where(e => (string)e.Attribute("property") == "belongs-to-collection")
                                   .Select(e => new EpubCollection(e, Refinement(metas, e, "collection-type")?.Value.Trim()))
                                   .Where(c => c.Type != "set")
                                   .ToList();
            var collection = collections.FirstOrDefault(c => c.Type == "series").Element ?? collections.FirstOrDefault().Element;

            if (model.Series == null && collection != null)
            {
                model.Series = BookMetadataModel.Value(collection.Value);

                model.SeriesIndex = BookMetadataModel.Value(Refinement(metas, collection, "group-position")?.Value);
            }
        }

        private string FindPageIsbn(ZipArchive archive)
        {
            long total = 0;

            foreach (var entry in archive.Entries.Where(e => e.Length <= MaxXmlEntryBytes && IsbnPageRegex.IsMatch(e.Name)))
            {
                total += entry.Length;

                if (total > ArchiveLimits.MaxTextEntryBytes)
                {
                    return null;
                }

                try
                {
                    using var entryStream = entry.Open();
                    using var memory = LimitedRead.ToMemory(entryStream, MaxXmlEntryBytes, entry.FullName);
                    using var reader = new StreamReader(memory);
                    var isbn = FindIsbn(reader.ReadToEnd());

                    if (isbn != null)
                    {
                        return isbn;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Unable to read EPUB page {0}", entry.FullName);
                }
            }

            return null;
        }

        private static string FindIsbn(string text)
        {
            if (text == null)
            {
                return null;
            }

            return IsbnRegex.Matches(WebUtility.HtmlDecode(TagRegex.Replace(text, " ")))
                            .Select(m => IsbnValidator.ToIsbn13(m.Groups["isbn"].Value))
                            .FirstOrDefault(isbn => isbn != null);
        }

        private static XElement Refinement(List<XElement> metas, XElement element, string property)
        {
            var id = (string)element.Attribute("id");

            return id == null ? null : metas.FirstOrDefault(e => (string)e.Attribute("refines") == "#" + id && (string)e.Attribute("property") == property);
        }

        private static string Meta(List<XElement> metas, string name)
        {
            return (string)metas.FirstOrDefault(e => (string)e.Attribute("name") == name)?.Attribute("content");
        }

        private static XDocument ReadXml(ZipArchive archive, string path)
        {
            var entry = archive.Entries.FirstOrDefault(e => e.FullName.Equals(path, StringComparison.OrdinalIgnoreCase));

            if (entry == null || entry.Length > MaxXmlEntryBytes)
            {
                return null;
            }

            using var entryStream = entry.Open();
            using var memory = LimitedRead.ToMemory(entryStream, MaxXmlEntryBytes, entry.FullName);

            return MetadataXml.Load(memory);
        }

        private readonly record struct EpubCollection(XElement Element, string Type);
    }
}
