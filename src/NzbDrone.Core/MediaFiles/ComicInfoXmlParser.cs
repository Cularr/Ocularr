using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicInfoXmlParser
    {
        ComicInfoModel Parse(Stream stream);
        ComicInfoModel Parse(string xmlContent);
    }

    public class ComicInfoXmlParser : IComicInfoXmlParser
    {
        private static readonly XmlReaderSettings XMLSettings = new()
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            MaxCharactersInDocument = 512 * 1024,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true
        };

        private readonly Logger _logger;

        public ComicInfoXmlParser(Logger logger)
        {
            _logger = logger;
        }

        public ComicInfoModel Parse(Stream stream)
        {
            try
            {
                using var reader = XmlReader.Create(stream, XMLSettings);
                var doc = XDocument.Load(reader);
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
                using var reader = XmlReader.Create(new StringReader(xmlContent), XMLSettings);
                var doc = XDocument.Load(reader);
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
                Series = GetStringValue(root, "Series"),
                Number = GetStringValue(root, "Number"),
                Volume = GetIntValue(root, "Volume"),
                Title = GetStringValue(root, "Title"),
                Summary = GetStringValue(root, "Summary"),
                Year = GetIntValue(root, "Year"),
                Month = GetIntValue(root, "Month"),
                Day = GetIntValue(root, "Day"),
                Writer = GetStringValue(root, "Writer"),
                Penciller = GetStringValue(root, "Penciller"),
                Inker = GetStringValue(root, "Inker"),
                Colorist = GetStringValue(root, "Colorist"),
                Letterer = GetStringValue(root, "Letterer"),
                CoverArtist = GetStringValue(root, "CoverArtist"),
                Editor = GetStringValue(root, "Editor"),
                Translator = GetStringValue(root, "Translator"),
                Publisher = GetStringValue(root, "Publisher"),
                Genre = GetStringValue(root, "Genre"),
                PageCount = GetIntValue(root, "PageCount") ?? 0,
                LanguageISO = GetStringValue(root, "LanguageISO"),
                Format = GetStringValue(root, "Format"),
                BlackAndWhite = GetStringValue(root, "BlackAndWhite"),
                Manga = GetStringValue(root, "Manga"),
                ScanInformation = GetStringValue(root, "ScanInformation"),
                AgeRating = GetStringValue(root, "AgeRating"),
                StoryArc = GetStringValue(root, "StoryArc"),
                StoryArcNumber = GetIntValue(root, "StoryArcNumber"),
                GTIN = GetStringValue(root, "GTIN"),
                Web = GetStringValue(root, "Web"),
                Notes = GetStringValue(root, "Notes"),
                Characters = GetStringValue(root, "Characters"),
                Teams = GetStringValue(root, "Teams"),
                Locations = GetStringValue(root, "Locations"),
                AlternateSeries = GetStringValue(root, "AlternateSeries"),
                AlternateNumber = GetIntValue(root, "AlternateNumber"),
                AlternateCount = GetIntValue(root, "AlternateCount"),
                Count = GetIntValue(root, "Count"),
                Imprint = GetStringValue(root, "Imprint"),
                SeriesGroup = GetStringValue(root, "SeriesGroup"),
                Tags = GetStringValue(root, "Tags"),
                MainCharacterOrTeam = GetStringValue(root, "MainCharacterOrTeam"),
                CommunityRating = GetDecimalValue(root, "CommunityRating"),
                Review = GetStringValue(root, "Review"),
                Pages = ParsePages(root)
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

        private static string GetStringValue(XElement root, string elementName)
        {
            var element = root.Element(elementName);
            var value = element?.Value?.Trim();
            return value.IsNullOrWhiteSpace() ? null : value;
        }

        private static int? GetIntValue(XElement root, string elementName)
        {
            var stringValue = GetStringValue(root, elementName);
            if (stringValue == null)
            {
                return null;
            }

            if (decimal.TryParse(stringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var decimalValue))
            {
                return (int)decimalValue;
            }

            return null;
        }

        private static decimal? GetDecimalValue(XElement root, string elementName)
        {
            var stringValue = GetStringValue(root, elementName);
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
