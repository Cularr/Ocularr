using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public class HardcoverParser : IParseImportListResponse
    {
        private static readonly Regex FormatSuffixRegex = new(@"\s*\((?:Manga|Manhwa|Manhua|Webtoon|Comics?|Graphic Novels?)\)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Dictionary<string, string> IdentifierLinks = new()
        {
            { "anilist", "AniList" },
            { "myanimelist", "MyAnimeList" },
            { "mal", "MyAnimeList" },
            { "kitsu", "Kitsu" },
            { "mangaupdates", "MangaUpdates" },
            { "mangadex", "MangaDex" },
            { "mangabaka", "MangaBaka" },
            { "comicvine", "ComicVine" },
            { "comic_vine", "ComicVine" },
            { "metron", "Metron" }
        };

        private readonly HashSet<string> _seenIds = new();

        public int LastEntryCount { get; private set; }

        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            var response = Json.Deserialize<HardcoverResponse>(importListResponse.Content);

            if (response.Errors is { Count: > 0 })
            {
                throw new ImportListException(importListResponse, "Hardcover returned an error: {0}", string.Join(", ", response.Errors.Select(e => e.Message)));
            }

            var userBooks = response.Data?.Me?.FirstOrDefault()?.UserBooks ?? [];

            LastEntryCount = userBooks.Count;

            return userBooks
                .Where(b => b?.Book != null)
                .Select(b => ToItem(b.Book))
                .Where(i => i.Title.IsNotNullOrWhiteSpace() && _seenIds.Add(i.ExternalLinks.Last().ExternalId))
                .ToList();
        }

        private static ImportListItemInfo ToItem(HardcoverBook book)
        {
            var series = book.BookSeries?.Where(s => s?.Series != null).OrderByDescending(s => s.Featured).FirstOrDefault()?.Series;

            if (series == null)
            {
                return new ImportListItemInfo
                {
                    Title = book.Title,
                    Year = book.ReleaseYear ?? 0,
                    ExternalLinks = new List<ExternalLink>
                    {
                        new ExternalLink { Name = "Hardcover", ExternalId = $"book-{book.Id}", Url = $"https://hardcover.app/books/{book.Slug}" }
                    }
                };
            }

            var links = GetIdentifierLinks(series.Identifiers);

            links.Add(new ExternalLink { Name = "Hardcover", ExternalId = series.Id.ToString(CultureInfo.InvariantCulture), Url = $"https://hardcover.app/series/{series.Slug}" });

            return new ImportListItemInfo
            {
                Title = series.Name.IsNullOrWhiteSpace() ? null : FormatSuffixRegex.Replace(series.Name, string.Empty),
                ExternalLinks = links
            };
        }

        private static List<ExternalLink> GetIdentifierLinks(JToken identifiers)
        {
            var links = new List<ExternalLink>();

            if (identifiers is not JObject identifierObject)
            {
                return links;
            }

            foreach (var property in identifierObject.Properties())
            {
                if (!IdentifierLinks.TryGetValue(property.Name.ToLowerInvariant(), out var name))
                {
                    continue;
                }

                var value = property.Value is JArray array ? array.FirstOrDefault() : property.Value;
                var id = value is JValue { Value: not null } jValue ? System.Convert.ToString(jValue.Value, CultureInfo.InvariantCulture) : null;

                if (id.IsNotNullOrWhiteSpace())
                {
                    links.Add(new ExternalLink { Name = name, ExternalId = id.Trim() });
                }
            }

            return links;
        }
    }
}
