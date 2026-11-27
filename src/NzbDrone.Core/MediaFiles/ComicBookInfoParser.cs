using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicBookInfoParser
    {
        ComicInfoModel Parse(string json);
    }

    // Reference: https://code.google.com/archive/p/comicbookinfo/wikis/Example.wiki
    public class ComicBookInfoParser : IComicBookInfoParser
    {
        public const string FileName = "comic-book-info.json";

        private const string RootKey = "ComicBookInfo/1.0";

        private static readonly Dictionary<string, string> TaggerLanguageNames = new(StringComparer.OrdinalIgnoreCase)
        {
            { "Modern Greek (1453-)", "el" },
            { "Norwegian Bokmål", "nb" },
            { "Malay (macrolanguage)", "ms" }
        };

        private static readonly HashSet<string> NameSuffixes = new(StringComparer.OrdinalIgnoreCase) { "Jr", "Jr.", "Sr", "Sr.", "II", "III", "IV" };

        private static readonly JsonDocumentOptions DocumentOptions = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

        private readonly Logger _logger;

        public ComicBookInfoParser(Logger logger)
        {
            _logger = logger;
        }

        public ComicInfoModel Parse(string json)
        {
            if (json.IsNullOrWhiteSpace() || !json.TrimStart().StartsWith('{'))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(json, DocumentOptions);

                if (document.RootElement.ValueKind != JsonValueKind.Object ||
                    !document.RootElement.TryGetProperty(RootKey, out var root) ||
                    root.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                return Map(root, GetString(document.RootElement, "appID"));
            }
            catch (JsonException ex)
            {
                _logger.Debug(ex, "Failed to parse ComicBookInfo");
                return null;
            }
        }

        private static ComicInfoModel Map(JsonElement root, string appId)
        {
            var rating = GetDecimal(root, "rating") / (appId?.StartsWith("comicbox", StringComparison.OrdinalIgnoreCase) == true ? 2 : 1);
            var credits = GetCredits(root);

            return new ComicInfoModel
            {
                Series = GetString(root, "series"),
                Title = GetString(root, "title"),
                Number = GetString(root, "issue"),
                Volume = GetInt(root, "volume"),
                Publisher = GetString(root, "publisher"),
                Year = GetInt(root, "publicationYear"),
                Month = GetInt(root, "publicationMonth"),
                Day = GetInt(root, "publicationDay"),
                Count = GetInt(root, "numberOfIssues"),
                PageCount = GetInt(root, "pages") ?? 0,
                Genre = JoinList(GetString(root, "genre")?.Split(',')),
                Tags = JoinList(GetStrings(root, "tags")),
                Summary = GetString(root, "comments"),
                LanguageISO = GetLanguage(GetString(root, "language")),
                CommunityRating = rating is >= 0 and <= 5 ? rating : null,
                Writer = JoinCredits(credits, "Writer", "Plotter", "Scripter"),
                Penciller = JoinCredits(credits, "Penciller", "Penciler", "Artist", "Breakdowns"),
                Inker = JoinCredits(credits, "Inker", "Artist", "Finishes"),
                Colorist = JoinCredits(credits, "Colorist", "Colorer", "Colourist", "Colourer"),
                Letterer = JoinCredits(credits, "Letterer"),
                CoverArtist = JoinCredits(credits, "Cover", "Covers", "Cover Artist", "CoverArtist"),
                Editor = JoinCredits(credits, "Editor"),
                Translator = JoinCredits(credits, "Translator")
            };
        }

        private static List<ComicCredit> GetCredits(JsonElement root)
        {
            if (!root.TryGetProperty("credits", out var credits) || credits.ValueKind != JsonValueKind.Array)
            {
                return new List<ComicCredit>();
            }

            return credits.EnumerateArray()
                          .Where(c => c.ValueKind == JsonValueKind.Object)
                          .Select(c => new ComicCredit(GetString(c, "person"), GetString(c, "role")))
                          .Where(c => c.Person != null && c.Role != null)
                          .Select(c => new ComicCredit(NormalizePerson(c.Person), c.Role))
                          .ToList();
        }

        private static string JoinCredits(List<ComicCredit> credits, params string[] roles)
        {
            return JoinList(credits.Where(c => roles.Any(r => r.Equals(c.Role, StringComparison.OrdinalIgnoreCase))).Select(c => c.Person));
        }

        private static string NormalizePerson(string person)
        {
            var parts = person.Split(',');

            return parts.Length == 2 && parts.All(p => p.IsNotNullOrWhiteSpace()) && !NameSuffixes.Contains(parts[1].Trim()) ? $"{parts[1].Trim()} {parts[0].Trim()}" : person.Trim();
        }

        private static string GetLanguage(string name)
        {
            if (name == null)
            {
                return null;
            }

            return TaggerLanguageNames.TryGetValue(name, out var code) ? code : IsoLanguages.FindByName(name)?.TwoLetterCode;
        }

        private static string JoinList(IEnumerable<string> values)
        {
            var list = values?.Select(v => v?.Trim()).Where(v => v.IsNotNullOrWhiteSpace()).Distinct().ToList();

            return list == null || list.Empty() ? null : list.Join(", ");
        }

        private static IEnumerable<string> GetStrings(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return value.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString());
        }

        private static string GetString(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out var value))
            {
                return null;
            }

            var text = value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                _ => null
            };

            return text.IsNullOrWhiteSpace() ? null : text.Trim();
        }

        private static decimal? GetDecimal(JsonElement root, string name)
        {
            return decimal.TryParse(GetString(root, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
        }

        private static int? GetInt(JsonElement root, string name)
        {
            var number = GetDecimal(root, name);

            return number is >= int.MinValue and <= int.MaxValue && number == decimal.Truncate(number.Value) ? (int)number : null;
        }

        private sealed record ComicCredit(string Person, string Role);
    }
}
