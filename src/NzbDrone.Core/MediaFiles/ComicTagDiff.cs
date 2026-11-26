using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicTagDiff
    {
        public static Dictionary<string, Tuple<string, string>> Diff(ComicTag oldInfo, ComicTag newInfo)
        {
            var output = new Dictionary<string, Tuple<string, string>>();

            if (oldInfo == null || newInfo == null)
            {
                return output;
            }

            CompareString(output, "Series", oldInfo.Series, newInfo.Series);
            CompareString(output, "Number", oldInfo.Number, newInfo.Number);
            CompareNullableInt(output, "Volume", oldInfo.Volume, newInfo.Volume);
            CompareString(output, "Title", oldInfo.Title, newInfo.Title);
            CompareString(output, "Summary", oldInfo.Summary, newInfo.Summary);
            CompareNullableInt(output, "Year", oldInfo.Year, newInfo.Year);
            CompareNullableInt(output, "Month", oldInfo.Month, newInfo.Month);
            CompareNullableInt(output, "Day", oldInfo.Day, newInfo.Day);
            CompareString(output, "Writer", oldInfo.Writer, newInfo.Writer);
            CompareString(output, "Penciller", oldInfo.Penciller, newInfo.Penciller);
            CompareString(output, "Inker", oldInfo.Inker, newInfo.Inker);
            CompareString(output, "Colorist", oldInfo.Colorist, newInfo.Colorist);
            CompareString(output, "Letterer", oldInfo.Letterer, newInfo.Letterer);
            CompareString(output, "CoverArtist", oldInfo.CoverArtist, newInfo.CoverArtist);
            CompareString(output, "Editor", oldInfo.Editor, newInfo.Editor);
            CompareString(output, "Translator", oldInfo.Translator, newInfo.Translator);
            CompareString(output, "Publisher", oldInfo.Publisher, newInfo.Publisher);
            CompareString(output, "Genre", oldInfo.Genre, newInfo.Genre);

            if (oldInfo.PageCount != newInfo.PageCount)
            {
                output.Add("PageCount", Tuple.Create(oldInfo.PageCount.ToString(), newInfo.PageCount.ToString()));
            }

            CompareString(output, "LanguageISO", oldInfo.LanguageISO, newInfo.LanguageISO);
            CompareString(output, "Format", oldInfo.Format, newInfo.Format);
            CompareString(output, "BlackAndWhite", oldInfo.BlackAndWhite, newInfo.BlackAndWhite);
            CompareString(output, "Manga", oldInfo.Manga, newInfo.Manga);
            CompareString(output, "ScanInformation", oldInfo.ScanInformation, newInfo.ScanInformation);
            CompareString(output, "AgeRating", oldInfo.AgeRating, newInfo.AgeRating);
            CompareString(output, "StoryArc", oldInfo.StoryArc, newInfo.StoryArc);
            CompareNullableInt(output, "StoryArcNumber", oldInfo.StoryArcNumber, newInfo.StoryArcNumber);
            CompareString(output, "GTIN", oldInfo.GTIN, newInfo.GTIN);
            CompareString(output, "Links", JoinLinks(oldInfo.Links), JoinLinks(newInfo.Links));
            CompareString(output, "Notes", oldInfo.Notes, newInfo.Notes);
            CompareString(output, "Characters", oldInfo.Characters, newInfo.Characters);
            CompareString(output, "Teams", oldInfo.Teams, newInfo.Teams);
            CompareString(output, "Locations", oldInfo.Locations, newInfo.Locations);
            CompareString(output, "AlternateSeries", oldInfo.AlternateSeries, newInfo.AlternateSeries);
            CompareString(output, "LocalizedSeries", oldInfo.LocalizedSeries, newInfo.LocalizedSeries);
            CompareNullableInt(output, "AlternateNumber", oldInfo.AlternateNumber, newInfo.AlternateNumber);
            CompareNullableInt(output, "AlternateCount", oldInfo.AlternateCount, newInfo.AlternateCount);
            CompareNullableInt(output, "Count", oldInfo.Count, newInfo.Count);
            CompareString(output, "Imprint", oldInfo.Imprint, newInfo.Imprint);
            CompareString(output, "SeriesGroup", oldInfo.SeriesGroup, newInfo.SeriesGroup);
            CompareString(output, "Tags", oldInfo.Tags, newInfo.Tags);
            CompareString(output, "MainCharacterOrTeam", oldInfo.MainCharacterOrTeam, newInfo.MainCharacterOrTeam);

            if (oldInfo.CommunityRating.HasValue != newInfo.CommunityRating.HasValue ||
                (oldInfo.CommunityRating.HasValue && newInfo.CommunityRating.HasValue &&
                 Math.Abs(oldInfo.CommunityRating.Value - newInfo.CommunityRating.Value) > 0.01m))
            {
                var oldValue = oldInfo.CommunityRating.HasValue ? oldInfo.CommunityRating.Value.ToString("F1", CultureInfo.InvariantCulture) : null;
                var newValue = newInfo.CommunityRating.HasValue ? newInfo.CommunityRating.Value.ToString("F1", CultureInfo.InvariantCulture) : null;
                output.Add("CommunityRating", Tuple.Create(oldValue, newValue));
            }

            CompareString(output, "Review", oldInfo.Review, newInfo.Review);

            return output;
        }

        public static Dictionary<string, Tuple<string, string>> DiffMetronInfo(ComicTag oldInfo, ComicTag newInfo)
        {
            var output = new Dictionary<string, Tuple<string, string>>();

            if (oldInfo == null || newInfo == null)
            {
                return output;
            }

            CompareString(output, "Stories", JoinLinks(oldInfo.Stories), JoinLinks(newInfo.Stories));
            CompareString(output, "CollectionTitle", oldInfo.CollectionTitle, newInfo.CollectionTitle);
            CompareString(output, "AlternativeNames", JoinLinks(oldInfo.AlternativeNames?.Select(n => $"{n.Name} ({n.Language})").ToList()), JoinLinks(newInfo.AlternativeNames?.Select(n => $"{n.Name} ({n.Language})").ToList()));

            return output;
        }

        private static string JoinLinks(List<string> links) => links?.Count > 0 ? string.Join(", ", links) : null;

        private static void CompareString(Dictionary<string, Tuple<string, string>> output, string field, string oldValue, string newValue)
        {
            var normalizedOld = oldValue.IsNullOrWhiteSpace() ? null : oldValue.Trim();
            var normalizedNew = newValue.IsNullOrWhiteSpace() ? null : newValue.Trim();

            if (!string.Equals(normalizedOld, normalizedNew, StringComparison.Ordinal))
            {
                output.Add(field, Tuple.Create(normalizedOld, normalizedNew));
            }
        }

        private static void CompareNullableInt(Dictionary<string, Tuple<string, string>> output, string field, int? oldValue, int? newValue)
        {
            if (oldValue != newValue)
            {
                output.Add(field, Tuple.Create(oldValue?.ToString(), newValue?.ToString()));
            }
        }
    }
}
