using System;
using System.Globalization;
using System.IO;
using System.Linq;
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

            return MetadataXml.Write(CreateComicInfoElement(model), "  ");
        }

        public void WriteToStream(ComicInfoModel model, Stream stream)
        {
            MetadataXml.WriteToStream(Write(model), stream);
        }

        private XElement CreateComicInfoElement(ComicInfoModel model)
        {
            var root = new XElement(
                "ComicInfo",
                new XAttribute(XNamespace.Xmlns + "xsi", Xsi),
                new XAttribute(Xsi + "noNamespaceSchemaLocation", "ComicInfo.xsd"));

            MetadataXml.AddElementIfNotEmpty(root, "Title", model.Title);
            MetadataXml.AddElementIfNotEmpty(root, "Series", model.Series);
            MetadataXml.AddElementIfNotEmpty(root, "Number", model.Number);

            if (model.Count.HasValue)
            {
                root.Add(new XElement("Count", model.Count.Value));
            }

            if (model.Volume.HasValue)
            {
                root.Add(new XElement("Volume", model.Volume.Value));
            }

            MetadataXml.AddElementIfNotEmpty(root, "AlternateSeries", model.AlternateSeries);

            if (model.AlternateNumber.HasValue)
            {
                root.Add(new XElement("AlternateNumber", model.AlternateNumber.Value));
            }

            if (model.AlternateCount.HasValue)
            {
                root.Add(new XElement("AlternateCount", model.AlternateCount.Value));
            }

            // Summary
            MetadataXml.AddElementIfNotEmpty(root, "Summary", model.Summary);
            MetadataXml.AddElementIfNotEmpty(root, "Notes", model.Notes);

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
            MetadataXml.AddElementIfNotEmpty(root, "Writer", model.Writer);
            MetadataXml.AddElementIfNotEmpty(root, "Penciller", model.Penciller);
            MetadataXml.AddElementIfNotEmpty(root, "Inker", model.Inker);
            MetadataXml.AddElementIfNotEmpty(root, "Colorist", model.Colorist);
            MetadataXml.AddElementIfNotEmpty(root, "Letterer", model.Letterer);
            MetadataXml.AddElementIfNotEmpty(root, "CoverArtist", model.CoverArtist);
            MetadataXml.AddElementIfNotEmpty(root, "Editor", model.Editor);
            MetadataXml.AddElementIfNotEmpty(root, "Translator", model.Translator);

            // Publishing information
            MetadataXml.AddElementIfNotEmpty(root, "Publisher", model.Publisher);
            MetadataXml.AddElementIfNotEmpty(root, "Imprint", model.Imprint);
            MetadataXml.AddElementIfNotEmpty(root, "Genre", model.Genre);
            MetadataXml.AddElementIfNotEmpty(root, "Tags", model.Tags);
            MetadataXml.AddElementIfNotEmpty(root, "Web", model.Web);

            // Page count
            if (model.PageCount > 0)
            {
                root.Add(new XElement("PageCount", model.PageCount));
            }

            // Language
            MetadataXml.AddElementIfNotEmpty(root, "LanguageISO", model.LanguageISO);

            // Format and source information
            MetadataXml.AddElementIfNotEmpty(root, "Format", model.Format);
            MetadataXml.AddElementIfNotEmpty(root, "BlackAndWhite", model.BlackAndWhite);
            MetadataXml.AddElementIfNotEmpty(root, "Manga", model.Manga);

            // Characters and story elements
            MetadataXml.AddElementIfNotEmpty(root, "Characters", model.Characters);
            MetadataXml.AddElementIfNotEmpty(root, "Teams", model.Teams);
            MetadataXml.AddElementIfNotEmpty(root, "Locations", model.Locations);

            // Scan information
            MetadataXml.AddElementIfNotEmpty(root, "ScanInformation", model.ScanInformation);

            // Story arc
            MetadataXml.AddElementIfNotEmpty(root, "StoryArc", model.StoryArc);

            if (model.StoryArcNumber.HasValue)
            {
                root.Add(new XElement("StoryArcNumber", model.StoryArcNumber.Value));
            }

            // Series group
            MetadataXml.AddElementIfNotEmpty(root, "SeriesGroup", model.SeriesGroup);

            // Age rating
            MetadataXml.AddElementIfNotEmpty(root, "AgeRating", model.AgeRating);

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

            // Community rating (0-5 scale)
            if (model.CommunityRating.HasValue)
            {
                root.Add(new XElement("CommunityRating", model.CommunityRating.Value.ToString("F1", CultureInfo.InvariantCulture)));
            }

            MetadataXml.AddElementIfNotEmpty(root, "MainCharacterOrTeam", model.MainCharacterOrTeam);

            // Review
            MetadataXml.AddElementIfNotEmpty(root, "Review", model.Review);

            // GTIN (ISBN/UPC)
            MetadataXml.AddElementIfNotEmpty(root, "GTIN", model.GTIN);

            // Kavita addition, not in the Anansi schema
            MetadataXml.AddElementIfNotEmpty(root, "LocalizedSeries", model.LocalizedSeries);

            if (model.OtherElements != null)
            {
                root.Add(model.OtherElements.Select(e => new XElement(e)));
            }

            return root;
        }
    }
}
