using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicInfoXmlWriter
    {
        string Write(ComicInfoModel model);
        void WriteToStream(ComicInfoModel model, Stream stream);
    }

    // Reference: https://anansi-project.github.io/docs/comicinfo/schemas/v2.1
    public class ComicInfoXmlWriter : IComicInfoXmlWriter
    {
        private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

        public string Write(ComicInfoModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                CreateComicInfoElement(model));

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                Encoding = new UTF8Encoding(false),
                OmitXmlDeclaration = false
            };

            using var buffer = new MemoryStream();

            using (var writer = XmlWriter.Create(buffer, settings))
            {
                doc.Save(writer);
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }

        public void WriteToStream(ComicInfoModel model, Stream stream)
        {
            var xml = Write(model);
            var bytes = Encoding.UTF8.GetBytes(xml);
            stream.Write(bytes, 0, bytes.Length);
        }

        private XElement CreateComicInfoElement(ComicInfoModel model)
        {
            var root = new XElement(
                "ComicInfo",
                new XAttribute(XNamespace.Xmlns + "xsi", Xsi),
                new XAttribute(Xsi + "noNamespaceSchemaLocation", "ComicInfo.xsd"));

            AddElementIfNotEmpty(root, "Title", model.Title);
            AddElementIfNotEmpty(root, "Series", model.Series);
            AddElementIfNotEmpty(root, "Number", model.Number);

            if (model.Count.HasValue)
            {
                root.Add(new XElement("Count", model.Count.Value));
            }

            if (model.Volume.HasValue)
            {
                root.Add(new XElement("Volume", model.Volume.Value));
            }

            AddElementIfNotEmpty(root, "AlternateSeries", model.AlternateSeries);

            if (model.AlternateNumber.HasValue)
            {
                root.Add(new XElement("AlternateNumber", model.AlternateNumber.Value));
            }

            if (model.AlternateCount.HasValue)
            {
                root.Add(new XElement("AlternateCount", model.AlternateCount.Value));
            }

            // Summary
            AddElementIfNotEmpty(root, "Summary", model.Summary);
            AddElementIfNotEmpty(root, "Notes", model.Notes);

            // Date information
            if (model.Year.HasValue)
            {
                root.Add(new XElement("Year", model.Year.Value));
            }

            if (model.Month.HasValue)
            {
                root.Add(new XElement("Month", model.Month.Value));
            }

            if (model.Day.HasValue)
            {
                root.Add(new XElement("Day", model.Day.Value));
            }

            // Creator credits (comma-separated strings)
            AddElementIfNotEmpty(root, "Writer", model.Writer);
            AddElementIfNotEmpty(root, "Penciller", model.Penciller);
            AddElementIfNotEmpty(root, "Inker", model.Inker);
            AddElementIfNotEmpty(root, "Colorist", model.Colorist);
            AddElementIfNotEmpty(root, "Letterer", model.Letterer);
            AddElementIfNotEmpty(root, "CoverArtist", model.CoverArtist);
            AddElementIfNotEmpty(root, "Editor", model.Editor);
            AddElementIfNotEmpty(root, "Translator", model.Translator);

            // Publishing information
            AddElementIfNotEmpty(root, "Publisher", model.Publisher);
            AddElementIfNotEmpty(root, "Imprint", model.Imprint);
            AddElementIfNotEmpty(root, "Genre", model.Genre);
            AddElementIfNotEmpty(root, "Tags", model.Tags);
            AddElementIfNotEmpty(root, "Web", model.Web);

            // Page count
            if (model.PageCount > 0)
            {
                root.Add(new XElement("PageCount", model.PageCount));
            }

            // Language
            AddElementIfNotEmpty(root, "LanguageISO", model.LanguageISO);

            // Format and source information
            AddElementIfNotEmpty(root, "Format", model.Format);
            AddElementIfNotEmpty(root, "BlackAndWhite", model.BlackAndWhite);
            AddElementIfNotEmpty(root, "Manga", model.Manga);

            // Characters and story elements
            AddElementIfNotEmpty(root, "Characters", model.Characters);
            AddElementIfNotEmpty(root, "Teams", model.Teams);
            AddElementIfNotEmpty(root, "Locations", model.Locations);
            AddElementIfNotEmpty(root, "MainCharacterOrTeam", model.MainCharacterOrTeam);

            // Scan information
            AddElementIfNotEmpty(root, "ScanInformation", model.ScanInformation);

            // Story arc
            AddElementIfNotEmpty(root, "StoryArc", model.StoryArc);

            if (model.StoryArcNumber.HasValue)
            {
                root.Add(new XElement("StoryArcNumber", model.StoryArcNumber.Value));
            }

            // Series group
            AddElementIfNotEmpty(root, "SeriesGroup", model.SeriesGroup);

            // Age rating
            AddElementIfNotEmpty(root, "AgeRating", model.AgeRating);

            // Community rating (0-5 scale)
            if (model.CommunityRating.HasValue)
            {
                root.Add(new XElement("CommunityRating", model.CommunityRating.Value.ToString("F1", CultureInfo.InvariantCulture)));
            }

            // Review
            AddElementIfNotEmpty(root, "Review", model.Review);

            // GTIN (ISBN/UPC)
            AddElementIfNotEmpty(root, "GTIN", model.GTIN);

            // Pages metadata (ComicInfo v2.0 spec)
            if (model.Pages != null && model.Pages.Count > 0)
            {
                var pagesEl = new XElement("Pages");

                foreach (var page in model.Pages)
                {
                    var pageEl = new XElement("Page",
                        new XAttribute("Image", page.Image),
                        new XAttribute("Type", page.Type.ToString()));

                    if (page.DoublePage)
                    {
                        pageEl.Add(new XAttribute("DoublePage", "true"));
                    }

                    if (page.ImageSize > 0)
                    {
                        pageEl.Add(new XAttribute("ImageSize", page.ImageSize));
                    }

                    if (page.Key.IsNotNullOrWhiteSpace())
                    {
                        pageEl.Add(new XAttribute("Key", page.Key));
                    }

                    if (page.Bookmark.IsNotNullOrWhiteSpace())
                    {
                        pageEl.Add(new XAttribute("Bookmark", page.Bookmark));
                    }

                    if (page.ImageWidth >= 0)
                    {
                        pageEl.Add(new XAttribute("ImageWidth", page.ImageWidth));
                    }

                    if (page.ImageHeight >= 0)
                    {
                        pageEl.Add(new XAttribute("ImageHeight", page.ImageHeight));
                    }

                    pagesEl.Add(pageEl);
                }

                root.Add(pagesEl);
            }

            return root;
        }

        private static void AddElementIfNotEmpty(XElement parent, string elementName, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parent.Add(new XElement(elementName, value));
            }
        }
    }
}
