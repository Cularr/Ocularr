using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles.MetronInfo
{
    public interface IMetronInfoXmlWriter
    {
        string Write(MetronInfoModel model);
        void WriteToStream(MetronInfoModel model, Stream stream);
    }

    public class MetronInfoXmlWriter : IMetronInfoXmlWriter
    {
        private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";
        private static readonly Regex LanguageCode = new("^[a-z]{2}$", RegexOptions.Compiled);
        private static readonly Regex CountryCode = new("^[A-Z]{2}$", RegexOptions.Compiled);

        private static readonly HashSet<string> Sources = typeof(MetronInformationSource).GetFields()
            .Select(f => (string)f.GetValue(null))
            .ToHashSet();

        private static readonly HashSet<string> Formats = typeof(MetronSeriesFormat).GetFields()
            .Select(f => (string)f.GetValue(null))
            .ToHashSet();

        private static readonly HashSet<string> Roles = typeof(MetronRoleValues).GetFields()
            .Select(f => (string)f.GetValue(null))
            .ToHashSet();

        public string Write(MetronInfoModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                CreateMetronInfoElement(model));

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "    ",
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

        public void WriteToStream(MetronInfoModel model, Stream stream)
        {
            var xml = Write(model);
            var bytes = Encoding.UTF8.GetBytes(xml);
            stream.Write(bytes, 0, bytes.Length);
        }

        private XElement CreateMetronInfoElement(MetronInfoModel model)
        {
            var root = new XElement(
                "MetronInfo",
                new XAttribute(XNamespace.Xmlns + "xsi", Xsi),
                new XAttribute(Xsi + "noNamespaceSchemaLocation", "MetronInfo.xsd"));

            if (model.Ids?.Any(i => Sources.Contains(i.Source)) == true)
            {
                root.Add(CreateIdsElement(model));
            }

            if (model.Publisher != null)
            {
                root.Add(CreatePublisherElement(model.Publisher));
            }

            root.Add(CreateSeriesElement(model.Series ?? new MetronInfoSeries()));

            AddElementIfNotEmpty(root, "MangaVolume", model.MangaVolume);
            AddElementIfNotEmpty(root, "CollectionTitle", model.CollectionTitle);
            AddElementIfNotEmpty(root, "Number", model.Number);
            AddElementIfNotEmpty(root, "AlternativeNumber", model.AlternativeNumber);

            if (model.Stories?.Count > 0)
            {
                root.Add(CreateStoriesElement(model));
            }

            AddElementIfNotEmpty(root, "Summary", model.Summary);
            AddElementIfNotEmpty(root, "Notes", model.Notes);

            if (model.Prices?.Any(p => p.Country != null && CountryCode.IsMatch(p.Country)) == true)
            {
                root.Add(CreatePricesElement(model));
            }

            if (model.CoverDate.HasValue)
            {
                root.Add(new XElement("CoverDate", model.CoverDate.Value.ToString("yyyy-MM-dd")));
            }

            if (model.StoreDate.HasValue)
            {
                root.Add(new XElement("StoreDate", model.StoreDate.Value.ToString("yyyy-MM-dd")));
            }

            if (model.PageCount > 0)
            {
                root.Add(new XElement("PageCount", model.PageCount));
            }

            if (model.Genres?.Count > 0)
            {
                root.Add(CreateResourcesElement("Genres", "Genre", model.Genres));
            }

            if (model.Tags?.Count > 0)
            {
                root.Add(CreateResourcesElement("Tags", "Tag", model.Tags));
            }

            if (model.Arcs?.Count > 0)
            {
                root.Add(CreateArcsElement(model));
            }

            if (model.Characters?.Count > 0)
            {
                root.Add(CreateResourcesElement("Characters", "Character", model.Characters));
            }

            if (model.Teams?.Count > 0)
            {
                root.Add(CreateResourcesElement("Teams", "Team", model.Teams));
            }

            if (model.Universes?.Count > 0)
            {
                root.Add(CreateUniversesElement(model));
            }

            if (model.Locations?.Count > 0)
            {
                root.Add(CreateResourcesElement("Locations", "Location", model.Locations));
            }

            if (model.Reprints?.Count > 0)
            {
                root.Add(CreateResourcesElement("Reprints", "Reprint", model.Reprints));
            }

            if (model.ISBN.IsNotNullOrWhiteSpace() || model.UPC.IsNotNullOrWhiteSpace())
            {
                root.Add(CreateGtinElement(model));
            }

            if (model.AgeRating != MetronAgeRating.Unknown)
            {
                root.Add(new XElement("AgeRating", FormatAgeRating(model.AgeRating)));
            }

            if (model.CommunityRating is { AverageRating: >= 0 and <= 5 } rating)
            {
                var ratingElement = new XElement("CommunityRating", new XElement("AverageRating", rating.AverageRating.ToString(CultureInfo.InvariantCulture)));

                if (rating.RatingCount > 0)
                {
                    ratingElement.Add(new XElement("RatingCount", rating.RatingCount.Value));
                }

                root.Add(ratingElement);
            }

            if (model.Urls?.Count > 0)
            {
                root.Add(CreateUrlsElement(model));
            }

            if (model.Credits?.Count > 0)
            {
                root.Add(CreateCreditsElement(model));
            }

            if (model.LastModified.HasValue)
            {
                root.Add(new XElement("LastModified", model.LastModified.Value.ToString("o")));
            }

            return root;
        }

        private XElement CreateIdsElement(MetronInfoModel model)
        {
            var idsElement = new XElement("IDS");
            var ids = model.Ids.Where(i => Sources.Contains(i.Source)).ToList();
            var primary = ids.FirstOrDefault(i => i.IsPrimary);

            foreach (var id in ids)
            {
                var idElement = new XElement("ID", id.Value);
                idElement.SetAttributeValue("source", id.Source);

                if (id == primary)
                {
                    idElement.SetAttributeValue("primary", "true");
                }

                idsElement.Add(idElement);
            }

            return idsElement;
        }

        private XElement CreatePublisherElement(MetronInfoPublisher publisher)
        {
            var element = new XElement("Publisher");

            if (publisher.Id.IsNotNullOrWhiteSpace())
            {
                element.SetAttributeValue("id", publisher.Id);
            }

            element.Add(new XElement("Name", publisher.Name));

            if (publisher.Imprint != null && publisher.Imprint.Value.IsNotNullOrWhiteSpace())
            {
                var imprintElement = new XElement("Imprint", publisher.Imprint.Value);

                if (publisher.Imprint.Id.IsNotNullOrWhiteSpace())
                {
                    imprintElement.SetAttributeValue("id", publisher.Imprint.Id);
                }

                element.Add(imprintElement);
            }

            return element;
        }

        private XElement CreateSeriesElement(MetronInfoSeries series)
        {
            var element = new XElement("Series");

            if (series.Id.IsNotNullOrWhiteSpace())
            {
                element.SetAttributeValue("id", series.Id);
            }

            if (series.Language != null && LanguageCode.IsMatch(series.Language))
            {
                element.SetAttributeValue("lang", series.Language);
            }

            element.Add(new XElement("Name", series.Name ?? string.Empty));

            AddElementIfNotEmpty(element, "SortName", series.SortName);

            if (series.Volume >= 0)
            {
                element.Add(new XElement("Volume", series.Volume.Value));
            }

            if (series.Format != null && Formats.Contains(series.Format))
            {
                element.Add(new XElement("Format", series.Format));
            }

            if (series.StartYear is >= 1000 and <= 9999)
            {
                element.Add(new XElement("StartYear", series.StartYear.Value));
            }

            if (series.IssueCount > 0)
            {
                element.Add(new XElement("IssueCount", series.IssueCount.Value));
            }

            if (series.VolumeCount > 0)
            {
                element.Add(new XElement("VolumeCount", series.VolumeCount.Value));
            }

            if (series.AlternativeNames?.Count > 0)
            {
                var altNamesElement = new XElement("AlternativeNames");

                foreach (var altName in series.AlternativeNames)
                {
                    var altNameElement = new XElement("AlternativeName", altName.Name);

                    if (altName.Id.IsNotNullOrWhiteSpace())
                    {
                        altNameElement.SetAttributeValue("id", altName.Id);
                    }

                    if (altName.Language != null && altName.Language != "en" && LanguageCode.IsMatch(altName.Language))
                    {
                        altNameElement.SetAttributeValue("lang", altName.Language);
                    }

                    altNamesElement.Add(altNameElement);
                }

                element.Add(altNamesElement);
            }

            return element;
        }

        private XElement CreateStoriesElement(MetronInfoModel model)
        {
            var element = new XElement("Stories");

            foreach (var story in model.Stories)
            {
                var storyElement = new XElement("Story", story.Title);

                if (story.Id.IsNotNullOrWhiteSpace())
                {
                    storyElement.SetAttributeValue("id", story.Id);
                }

                element.Add(storyElement);
            }

            return element;
        }

        private XElement CreatePricesElement(MetronInfoModel model)
        {
            var element = new XElement("Prices");

            foreach (var price in model.Prices.Where(p => p.Country != null && CountryCode.IsMatch(p.Country)))
            {
                var priceElement = new XElement("Price", price.Value.ToString(CultureInfo.InvariantCulture));
                priceElement.SetAttributeValue("country", price.Country);
                element.Add(priceElement);
            }

            return element;
        }

        private XElement CreateResourcesElement(string containerName, string elementName, List<MetronInfoResource> resources)
        {
            var container = new XElement(containerName);

            foreach (var resource in resources)
            {
                var element = new XElement(elementName, resource.Value);

                if (resource.Id.IsNotNullOrWhiteSpace())
                {
                    element.SetAttributeValue("id", resource.Id);
                }

                container.Add(element);
            }

            return container;
        }

        private XElement CreateArcsElement(MetronInfoModel model)
        {
            var element = new XElement("Arcs");

            foreach (var arc in model.Arcs)
            {
                var arcElement = new XElement("Arc");

                if (arc.Id.IsNotNullOrWhiteSpace())
                {
                    arcElement.SetAttributeValue("id", arc.Id);
                }

                arcElement.Add(new XElement("Name", arc.Name));

                if (arc.Number > 0)
                {
                    arcElement.Add(new XElement("Number", arc.Number.Value));
                }

                element.Add(arcElement);
            }

            return element;
        }

        private XElement CreateUniversesElement(MetronInfoModel model)
        {
            var element = new XElement("Universes");

            foreach (var universe in model.Universes)
            {
                var universeElement = new XElement("Universe");

                if (universe.Id.IsNotNullOrWhiteSpace())
                {
                    universeElement.SetAttributeValue("id", universe.Id);
                }

                universeElement.Add(new XElement("Name", universe.Name));

                if (universe.Designation.IsNotNullOrWhiteSpace())
                {
                    universeElement.Add(new XElement("Designation", universe.Designation));
                }

                element.Add(universeElement);
            }

            return element;
        }

        private XElement CreateGtinElement(MetronInfoModel model)
        {
            var element = new XElement("GTIN");

            if (model.ISBN.IsNotNullOrWhiteSpace())
            {
                element.Add(new XElement("ISBN", model.ISBN));
            }

            if (model.UPC.IsNotNullOrWhiteSpace())
            {
                element.Add(new XElement("UPC", model.UPC));
            }

            return element;
        }

        private XElement CreateUrlsElement(MetronInfoModel model)
        {
            var element = new XElement("URLs");
            var primary = model.Urls.FirstOrDefault(u => u.IsPrimary);

            foreach (var url in model.Urls)
            {
                var urlElement = new XElement("URL", url.Url);

                if (url == primary)
                {
                    urlElement.SetAttributeValue("primary", "true");
                }

                element.Add(urlElement);
            }

            return element;
        }

        private XElement CreateCreditsElement(MetronInfoModel model)
        {
            var element = new XElement("Credits");

            foreach (var credit in model.Credits)
            {
                var creditElement = new XElement("Credit");

                var creatorElement = new XElement("Creator", credit.Creator.Value);

                if (credit.Creator.Id.IsNotNullOrWhiteSpace())
                {
                    creatorElement.SetAttributeValue("id", credit.Creator.Id);
                }

                creditElement.Add(creatorElement);

                if (credit.Roles?.Count > 0)
                {
                    var rolesElement = new XElement("Roles");

                    foreach (var role in credit.Roles)
                    {
                        var roleElement = new XElement("Role", Roles.Contains(role.Name) ? role.Name : MetronRoleValues.Other);

                        if (role.Id.IsNotNullOrWhiteSpace())
                        {
                            roleElement.SetAttributeValue("id", role.Id);
                        }

                        rolesElement.Add(roleElement);
                    }

                    creditElement.Add(rolesElement);
                }

                element.Add(creditElement);
            }

            return element;
        }

        private static void AddElementIfNotEmpty(XElement parent, string elementName, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parent.Add(new XElement(elementName, value));
            }
        }

        private static string FormatAgeRating(MetronAgeRating rating) => rating switch
        {
            MetronAgeRating.Everyone => "Everyone",
            MetronAgeRating.Teen => "Teen",
            MetronAgeRating.TeenPlus => "Teen Plus",
            MetronAgeRating.Mature => "Mature",
            MetronAgeRating.Explicit => "Explicit",
            MetronAgeRating.Adult => "Adult",
            _ => "Unknown"
        };
    }
}
