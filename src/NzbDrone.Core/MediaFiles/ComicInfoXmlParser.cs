using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NLog;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicInfoXmlParser
    {
        ComicInfoModel Parse(Stream stream);
        ComicInfoModel Parse(string xmlContent);
    }

    public class ComicInfoXmlParser : IComicInfoXmlParser
    {
        private static readonly HashSet<string> KnownElements = typeof(ComicInfoModel).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        private readonly Logger _logger;

        public ComicInfoXmlParser(Logger logger)
        {
            _logger = logger;
        }

        public ComicInfoModel Parse(Stream stream)
        {
            try
            {
                var doc = MetadataXml.Load(stream);
                return ParseDocument(doc);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to parse ComicInfo.xml from stream");
                return null;
            }
        }

        public ComicInfoModel Parse(string xmlContent)
        {
            try
            {
                var doc = MetadataXml.Load(xmlContent);
                return ParseDocument(doc);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to parse ComicInfo.xml from string");
                return null;
            }
        }

        private ComicInfoModel ParseDocument(XDocument doc)
        {
            var root = doc.Root;

            if (root != null && root.Name.Namespace != XNamespace.None)
            {
                var comicInfoNamespace = root.Name.Namespace;

                foreach (var element in root.DescendantsAndSelf().Where(e => e.Name.Namespace == comicInfoNamespace).ToList())
                {
                    element.Attributes().Where(a => a.IsNamespaceDeclaration && a.Name.LocalName == "xmlns").Remove();
                    element.Name = element.Name.LocalName;
                }
            }

            if (root != null && root.Name.LocalName.Equals("comicbook", StringComparison.OrdinalIgnoreCase))
            {
                var fieldNames = typeof(ComicInfoModel).GetProperties().ToDictionary(p => p.Name, p => p.Name, StringComparer.OrdinalIgnoreCase);
                fieldNames["issue"] = "Number";
                root = new XElement("ComicInfo", root.Elements()
                    .Where(e => fieldNames.ContainsKey(e.Name.LocalName))
                    .Select(e => new XElement(fieldNames[e.Name.LocalName], e.Value)));
            }

            if (root == null || !root.Name.LocalName.Equals("ComicInfo", StringComparison.OrdinalIgnoreCase))
            {
                _logger.Debug("Root element is not ComicInfo");
                return null;
            }

            return new ComicInfoModel
            {
                Series = MetadataXml.GetString(root, "Series"),
                Number = MetadataXml.GetString(root, "Number"),
                Volume = GetSetInt(root, "Volume"),
                Title = MetadataXml.GetString(root, "Title"),
                Summary = MetadataXml.GetString(root, "Summary"),
                Year = GetSetInt(root, "Year"),
                Month = GetSetInt(root, "Month"),
                Day = GetSetInt(root, "Day"),
                Writer = MetadataXml.GetString(root, "Writer"),
                Penciller = MetadataXml.GetString(root, "Penciller"),
                Inker = MetadataXml.GetString(root, "Inker"),
                Colorist = MetadataXml.GetString(root, "Colorist"),
                Letterer = MetadataXml.GetString(root, "Letterer"),
                CoverArtist = MetadataXml.GetString(root, "CoverArtist"),
                Editor = MetadataXml.GetString(root, "Editor"),
                Translator = MetadataXml.GetString(root, "Translator"),
                Publisher = MetadataXml.GetString(root, "Publisher"),
                Genre = MetadataXml.GetString(root, "Genre"),
                PageCount = GetSetInt(root, "PageCount") ?? 0,
                LanguageISO = MetadataXml.GetString(root, "LanguageISO"),
                Format = MetadataXml.GetString(root, "Format"),
                BlackAndWhite = MetadataXml.GetString(root, "BlackAndWhite"),
                Manga = MetadataXml.GetString(root, "Manga"),
                ScanInformation = MetadataXml.GetString(root, "ScanInformation"),
                AgeRating = MetadataXml.GetString(root, "AgeRating"),
                StoryArc = MetadataXml.GetString(root, "StoryArc"),
                StoryArcNumber = MetadataXml.GetInt(root, "StoryArcNumber"),
                GTIN = MetadataXml.GetString(root, "GTIN"),
                Web = MetadataXml.GetString(root, "Web"),
                Notes = MetadataXml.GetString(root, "Notes"),
                Characters = MetadataXml.GetString(root, "Characters"),
                Teams = MetadataXml.GetString(root, "Teams"),
                Locations = MetadataXml.GetString(root, "Locations"),
                AlternateSeries = MetadataXml.GetString(root, "AlternateSeries"),
                LocalizedSeries = MetadataXml.GetString(root, "LocalizedSeries"),
                AlternateNumber = MetadataXml.GetInt(root, "AlternateNumber"),
                AlternateCount = GetSetInt(root, "AlternateCount"),
                Count = GetSetInt(root, "Count"),
                Imprint = MetadataXml.GetString(root, "Imprint"),
                SeriesGroup = MetadataXml.GetString(root, "SeriesGroup"),
                Tags = MetadataXml.GetString(root, "Tags"),
                MainCharacterOrTeam = MetadataXml.GetString(root, "MainCharacterOrTeam"),
                CommunityRating = GetDecimalValue(root, "CommunityRating"),
                Review = MetadataXml.GetString(root, "Review"),
                Pages = ParsePages(root),
                OtherElements = root.Elements().Where(e => e.Name.Namespace != XNamespace.None || !KnownElements.Contains(e.Name.LocalName)).ToList()
            };
        }

        private static List<ComicPageInfo> ParsePages(XElement root)
        {
            var pagesElement = root.Element("Pages");

            if (pagesElement == null)
            {
                return null;
            }

            var pages = new List<ComicPageInfo>();

            foreach (var pageEl in pagesElement.Elements("Page"))
            {
                var page = new ComicPageInfo
                {
                    Image = (int?)pageEl.Attribute("Image") ?? 0,
                    DoublePage = (bool?)pageEl.Attribute("DoublePage") ?? false,
                    ImageSize = (long?)pageEl.Attribute("ImageSize") ?? 0,
                    Key = (string)pageEl.Attribute("Key"),
                    Bookmark = (string)pageEl.Attribute("Bookmark"),
                    ImageWidth = (int?)pageEl.Attribute("ImageWidth") ?? -1,
                    ImageHeight = (int?)pageEl.Attribute("ImageHeight") ?? -1
                };

                var typeStr = (string)pageEl.Attribute("Type");

                if (typeStr != null && Enum.TryParse<ComicPageType>(typeStr, out var pageType))
                {
                    page.Type = pageType;
                }

                pages.Add(page);
            }

            return pages.Count > 0 ? pages : null;
        }

        private static int? GetSetInt(XElement root, string elementName)
        {
            var value = MetadataXml.GetInt(root, elementName);

            return value < 0 ? null : value;
        }

        private static decimal? GetDecimalValue(XElement root, string elementName)
        {
            var stringValue = MetadataXml.GetString(root, elementName);

            if (stringValue == null)
            {
                return null;
            }

            if (decimal.TryParse(stringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var decimalValue))
            {
                return decimalValue;
            }

            return null;
        }
    }
}
