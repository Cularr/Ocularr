using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles.MetronInfo
{
    public interface IMetronInfoXmlParser
    {
        MetronInfoModel Parse(Stream stream);
        MetronInfoModel Parse(string xmlContent);
    }

    public class MetronInfoXmlParser : IMetronInfoXmlParser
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

        public MetronInfoXmlParser(Logger logger)
        {
            _logger = logger;
        }

        public MetronInfoModel Parse(Stream stream)
        {
            try
            {
                using var reader = XmlReader.Create(stream, XMLSettings);
                var doc = XDocument.Load(reader);
                return ParseDocument(doc);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to parse MetronInfo.xml from stream");
                return null;
            }
        }

        public MetronInfoModel Parse(string xmlContent)
        {
            try
            {
                using var reader = XmlReader.Create(new StringReader(xmlContent), XMLSettings);
                var doc = XDocument.Load(reader);
                return ParseDocument(doc);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to parse MetronInfo.xml from string");
                return null;
            }
        }

        private MetronInfoModel ParseDocument(XDocument doc)
        {
            var root = doc.Root;

            if (root == null || !root.Name.LocalName.Equals("MetronInfo", StringComparison.OrdinalIgnoreCase))
            {
                _logger.Debug("Root element is not MetronInfo");
                return null;
            }

            return new MetronInfoModel
            {
                Ids = ParseIds(root.Element("IDS")),
                Publisher = ParsePublisher(root.Element("Publisher")),
                Series = ParseSeries(root.Element("Series")),
                MangaVolume = GetStringValue(root, "MangaVolume"),
                CollectionTitle = GetStringValue(root, "CollectionTitle"),
                Number = GetStringValue(root, "Number"),
                AlternativeNumber = GetStringValue(root, "AlternativeNumber"),
                Stories = ParseStories(root.Element("Stories")),
                Summary = GetStringValue(root, "Summary"),
                Notes = GetStringValue(root, "Notes"),
                Prices = ParsePrices(root.Element("Prices")),
                CoverDate = GetDateValue(root, "CoverDate"),
                StoreDate = GetDateValue(root, "StoreDate"),
                PageCount = GetIntValue(root, "PageCount") ?? 0,
                Genres = ParseResources(root.Element("Genres"), "Genre"),
                Tags = ParseResources(root.Element("Tags"), "Tag"),
                Arcs = ParseArcs(root.Element("Arcs")),
                Characters = ParseResources(root.Element("Characters"), "Character"),
                Teams = ParseResources(root.Element("Teams"), "Team"),
                Universes = ParseUniverses(root.Element("Universes")),
                Locations = ParseResources(root.Element("Locations"), "Location"),
                Reprints = ParseResources(root.Element("Reprints"), "Reprint"),
                ISBN = GetGtinValue(root, "ISBN"),
                UPC = GetGtinValue(root, "UPC"),
                AgeRating = ParseAgeRating(GetStringValue(root, "AgeRating")),
                CommunityRating = ParseCommunityRating(root.Element("CommunityRating")),
                Urls = ParseUrls(root.Element("URLs")),
                Credits = ParseCredits(root.Element("Credits")),
                LastModified = GetDateTimeValue(root, "LastModified")
            };
        }

        private List<MetronInfoId> ParseIds(XElement idsElement)
        {
            var ids = new List<MetronInfoId>();

            if (idsElement == null)
            {
                return ids;
            }

            foreach (var idElement in idsElement.Elements("ID"))
            {
                var id = new MetronInfoId
                {
                    Source = GetAttributeValue(idElement, "source"),
                    Value = idElement.Value?.Trim(),
                    IsPrimary = GetBoolAttributeValue(idElement, "primary")
                };

                if (id.Value.IsNotNullOrWhiteSpace())
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        private MetronInfoPublisher ParsePublisher(XElement publisherElement)
        {
            if (publisherElement == null)
            {
                return null;
            }

            var imprintElement = publisherElement.Element("Imprint");

            return new MetronInfoPublisher
            {
                Id = GetAttributeValue(publisherElement, "id"),
                Name = GetStringValue(publisherElement, "Name"),
                Imprint = imprintElement != null
                    ? new MetronInfoResource
                    {
                        Id = GetAttributeValue(imprintElement, "id"),
                        Value = imprintElement.Value?.Trim()
                    }
                    : null
            };
        }

        private MetronInfoSeries ParseSeries(XElement seriesElement)
        {
            if (seriesElement == null)
            {
                return null;
            }

            return new MetronInfoSeries
            {
                Id = GetAttributeValue(seriesElement, "id"),
                Language = GetAttributeValue(seriesElement, "lang") ?? "en",
                Name = GetStringValue(seriesElement, "Name"),
                SortName = GetStringValue(seriesElement, "SortName"),
                Volume = GetIntValue(seriesElement, "Volume"),
                Format = GetStringValue(seriesElement, "Format"),
                StartYear = GetYearValue(seriesElement, "StartYear"),
                IssueCount = GetIntValue(seriesElement, "IssueCount"),
                VolumeCount = GetIntValue(seriesElement, "VolumeCount"),
                AlternativeNames = ParseAlternativeNames(seriesElement.Element("AlternativeNames"))
            };
        }

        private List<MetronInfoAlternativeName> ParseAlternativeNames(XElement altNamesElement)
        {
            var names = new List<MetronInfoAlternativeName>();

            if (altNamesElement == null)
            {
                return names;
            }

            foreach (var nameElement in altNamesElement.Elements("AlternativeName"))
            {
                var name = new MetronInfoAlternativeName
                {
                    Id = GetAttributeValue(nameElement, "id"),
                    Language = GetAttributeValue(nameElement, "lang") ?? "en",
                    Name = nameElement.Value?.Trim()
                };

                if (name.Name.IsNotNullOrWhiteSpace())
                {
                    names.Add(name);
                }
            }

            return names;
        }

        private List<MetronInfoStory> ParseStories(XElement storiesElement)
        {
            var stories = new List<MetronInfoStory>();

            if (storiesElement == null)
            {
                return stories;
            }

            foreach (var storyElement in storiesElement.Elements("Story"))
            {
                var story = new MetronInfoStory
                {
                    Id = GetAttributeValue(storyElement, "id"),
                    Title = storyElement.Value?.Trim()
                };

                if (story.Title.IsNotNullOrWhiteSpace())
                {
                    stories.Add(story);
                }
            }

            return stories;
        }

        private List<MetronInfoPrice> ParsePrices(XElement pricesElement)
        {
            var prices = new List<MetronInfoPrice>();

            if (pricesElement == null)
            {
                return prices;
            }

            foreach (var priceElement in pricesElement.Elements("Price"))
            {
                var country = GetAttributeValue(priceElement, "country");

                if (country.IsNullOrWhiteSpace())
                {
                    continue;
                }

                if (decimal.TryParse(priceElement.Value?.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
                {
                    prices.Add(new MetronInfoPrice
                    {
                        Country = country,
                        Value = value
                    });
                }
            }

            return prices;
        }

        private List<MetronInfoResource> ParseResources(XElement containerElement, string elementName)
        {
            var resources = new List<MetronInfoResource>();

            if (containerElement == null)
            {
                return resources;
            }

            foreach (var element in containerElement.Elements(elementName))
            {
                var resource = new MetronInfoResource
                {
                    Id = GetAttributeValue(element, "id"),
                    Value = element.Value?.Trim()
                };

                if (resource.Value.IsNotNullOrWhiteSpace())
                {
                    resources.Add(resource);
                }
            }

            return resources;
        }

        private List<MetronInfoArc> ParseArcs(XElement arcsElement)
        {
            var arcs = new List<MetronInfoArc>();

            if (arcsElement == null)
            {
                return arcs;
            }

            foreach (var arcElement in arcsElement.Elements("Arc"))
            {
                var arc = new MetronInfoArc
                {
                    Id = GetAttributeValue(arcElement, "id"),
                    Name = GetStringValue(arcElement, "Name"),
                    Number = GetIntValue(arcElement, "Number")
                };

                if (arc.Name.IsNotNullOrWhiteSpace())
                {
                    arcs.Add(arc);
                }
            }

            return arcs;
        }

        private List<MetronInfoUniverse> ParseUniverses(XElement universesElement)
        {
            var universes = new List<MetronInfoUniverse>();

            if (universesElement == null)
            {
                return universes;
            }

            foreach (var universeElement in universesElement.Elements("Universe"))
            {
                var universe = new MetronInfoUniverse
                {
                    Id = GetAttributeValue(universeElement, "id"),
                    Name = GetStringValue(universeElement, "Name"),
                    Designation = GetStringValue(universeElement, "Designation")
                };

                if (universe.Name.IsNotNullOrWhiteSpace())
                {
                    universes.Add(universe);
                }
            }

            return universes;
        }

        private List<MetronInfoUrl> ParseUrls(XElement urlsElement)
        {
            var urls = new List<MetronInfoUrl>();

            if (urlsElement == null)
            {
                return urls;
            }

            foreach (var urlElement in urlsElement.Elements("URL"))
            {
                var url = new MetronInfoUrl
                {
                    Url = urlElement.Value?.Trim(),
                    IsPrimary = GetBoolAttributeValue(urlElement, "primary")
                };

                if (url.Url.IsNotNullOrWhiteSpace())
                {
                    urls.Add(url);
                }
            }

            return urls;
        }

        private List<MetronInfoCredit> ParseCredits(XElement creditsElement)
        {
            var credits = new List<MetronInfoCredit>();

            if (creditsElement == null)
            {
                return credits;
            }

            foreach (var creditElement in creditsElement.Elements("Credit"))
            {
                var creatorElement = creditElement.Element("Creator");

                if (creatorElement == null)
                {
                    continue;
                }

                var credit = new MetronInfoCredit
                {
                    Creator = new MetronInfoResource
                    {
                        Id = GetAttributeValue(creatorElement, "id"),
                        Value = creatorElement.Value?.Trim()
                    },
                    Roles = ParseRoles(creditElement.Element("Roles"))
                };

                if (credit.Creator.Value.IsNotNullOrWhiteSpace())
                {
                    credits.Add(credit);
                }
            }

            return credits;
        }

        private List<MetronInfoRole> ParseRoles(XElement rolesElement)
        {
            var roles = new List<MetronInfoRole>();

            if (rolesElement == null)
            {
                return roles;
            }

            foreach (var roleElement in rolesElement.Elements("Role"))
            {
                var role = new MetronInfoRole
                {
                    Id = GetAttributeValue(roleElement, "id"),
                    Name = roleElement.Value?.Trim()
                };

                if (role.Name.IsNotNullOrWhiteSpace())
                {
                    roles.Add(role);
                }
            }

            return roles;
        }

        private static MetronInfoCommunityRating ParseCommunityRating(XElement ratingElement)
        {
            var average = ratingElement == null ? null : GetStringValue(ratingElement, "AverageRating");

            if (!decimal.TryParse(average, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) || value < 0 || value > 5)
            {
                return null;
            }

            return new MetronInfoCommunityRating
            {
                AverageRating = value,
                RatingCount = GetIntValue(ratingElement, "RatingCount")
            };
        }

        private MetronAgeRating ParseAgeRating(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return MetronAgeRating.Unknown;
            }

            return value.ToLowerInvariant() switch
            {
                "everyone" => MetronAgeRating.Everyone,
                "teen" => MetronAgeRating.Teen,
                "teen plus" => MetronAgeRating.TeenPlus,
                "mature" => MetronAgeRating.Mature,
                "explicit" => MetronAgeRating.Explicit,
                "adult" => MetronAgeRating.Adult,
                _ => MetronAgeRating.Unknown
            };
        }

        private string GetGtinValue(XElement root, string elementName)
        {
            var gtinElement = root.Element("GTIN");

            if (gtinElement == null)
            {
                return null;
            }

            return GetStringValue(gtinElement, elementName);
        }

        private static string GetStringValue(XElement parent, string elementName)
        {
            var element = parent.Element(elementName);
            var value = element?.Value?.Trim();
            return value.IsNullOrWhiteSpace() ? null : value;
        }

        private static int? GetIntValue(XElement parent, string elementName)
        {
            var stringValue = GetStringValue(parent, elementName);
            if (stringValue == null)
            {
                return null;
            }

            if (int.TryParse(stringValue, out var value))
            {
                return value;
            }

            return null;
        }

        private static int? GetYearValue(XElement parent, string elementName)
        {
            var stringValue = GetStringValue(parent, elementName);
            if (stringValue == null)
            {
                return null;
            }

            if (stringValue.Length >= 4 && int.TryParse(stringValue.AsSpan(0, 4), out var year))
            {
                return year;
            }

            return null;
        }

        private static DateTime? GetDateValue(XElement parent, string elementName)
        {
            var stringValue = GetStringValue(parent, elementName);
            if (stringValue == null)
            {
                return null;
            }

            if (DateTime.TryParseExact(stringValue, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date;
            }

            if (DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return date;
            }

            return null;
        }

        private static DateTime? GetDateTimeValue(XElement parent, string elementName)
        {
            var stringValue = GetStringValue(parent, elementName);
            if (stringValue == null)
            {
                return null;
            }

            if (DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dateTime))
            {
                return dateTime;
            }

            return null;
        }

        private static string GetAttributeValue(XElement element, string attributeName)
        {
            var attribute = element?.Attribute(attributeName);
            var value = attribute?.Value?.Trim();
            return value.IsNullOrWhiteSpace() ? null : value;
        }

        private static bool GetBoolAttributeValue(XElement element, string attributeName)
        {
            var value = GetAttributeValue(element, attributeName);
            return value != null && (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1");
        }
    }
}
