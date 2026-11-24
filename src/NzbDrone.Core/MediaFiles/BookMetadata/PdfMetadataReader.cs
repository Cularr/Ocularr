using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using NLog;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.BookMetadata
{
    public interface IPdfMetadataReader
    {
        BookMetadataModel Read(PdfDocument document);
    }

    public class PdfMetadataReader : IPdfMetadataReader
    {
        private const string DublinCore = "http://purl.org/dc/elements/1.1/";

        private readonly Logger _logger;

        public PdfMetadataReader(Logger logger)
        {
            _logger = logger;
        }

        public BookMetadataModel Read(PdfDocument document)
        {
            var model = new BookMetadataModel();

            try
            {
                if (document.TryGetXmpMetadata(out var xmp))
                {
                    PopulateFromXmp(model, xmp);
                }

                var info = document.Information;

                model.Title ??= BookMetadataModel.Value(info.Title);

                if (model.Authors.Count == 0)
                {
                    model.AddAuthor(info.Author);
                }

                model.SetDate(info.CreationDate);
                model.PageCount = document.NumberOfPages;
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read PDF metadata");
                return new BookMetadataModel();
            }

            return model;
        }

        private void PopulateFromXmp(BookMetadataModel model, XmpMetadata xmp)
        {
            XDocument document;

            try
            {
                var bytes = ReadXmpBytes(xmp.MetadataStreamToken);

                if (bytes == null)
                {
                    return;
                }

                using var memory = new MemoryStream(bytes);
                document = MetadataXml.Load(memory);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read PDF XMP metadata");
                return;
            }

            var elements = document.Descendants().ToList();

            model.Title = Values(elements, DublinCore, "title").FirstOrDefault();
            model.Publisher = Values(elements, DublinCore, "publisher").FirstOrDefault();
            model.Language = Values(elements, DublinCore, "language").FirstOrDefault();
            model.SetDate(Values(elements, DublinCore, "date").FirstOrDefault());
            Values(elements, DublinCore, "creator").ToList().ForEach(model.AddAuthor);
            Values(elements, DublinCore, "identifier").ToList().ForEach(model.SetIsbn);

            foreach (var isbn in elements.Where(e => e.Name.LocalName.Equals("isbn", StringComparison.OrdinalIgnoreCase)))
            {
                model.SetIsbn(isbn.Value);
            }

            var series = elements.FirstOrDefault(e => e.Name.LocalName == "series" && e.Name.NamespaceName.Contains("calibre", StringComparison.OrdinalIgnoreCase));

            if (series != null)
            {
                model.Series = BookMetadataModel.Value(series.Elements().FirstOrDefault(e => e.Name.LocalName == "value")?.Value ?? series.Value);
                model.SeriesIndex = BookMetadataModel.Value(series.Descendants().FirstOrDefault(e => e.Name.LocalName == "series_index")?.Value);
            }
        }

        private static IEnumerable<string> Values(List<XElement> elements, string ns, string name)
        {
            var element = elements.FirstOrDefault(e => e.Name.LocalName == name && e.Name.NamespaceName == ns);

            if (element == null)
            {
                return Enumerable.Empty<string>();
            }

            var items = element.Descendants().Where(e => e.Name.LocalName == "li").Select(e => e.Value).ToList();

            return (items.Count > 0 ? items : new List<string> { element.Value }).Select(BookMetadataModel.Value).Where(v => v != null);
        }

        private static byte[] ReadXmpBytes(StreamToken token)
        {
            var data = token.Data.ToArray();

            if (data.Length > ArchiveLimits.MaxTextEntryBytes)
            {
                return null;
            }

            if (!token.StreamDictionary.TryGet(NameToken.Filter, out var filter))
            {
                return data;
            }

            var name = filter as NameToken ?? (filter as ArrayToken)?.Data.OfType<NameToken>().SingleOrDefault();

            if (name == null || name != NameToken.FlateDecode)
            {
                return null;
            }

            using var compressed = new MemoryStream(data);
            using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
            using var output = LimitedRead.ToMemory(zlib, ArchiveLimits.MaxTextEntryBytes, "XMP");

            return output.ToArray();
        }
    }
}
