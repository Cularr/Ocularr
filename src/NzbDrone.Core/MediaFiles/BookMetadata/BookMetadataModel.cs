using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles.BookMetadata
{
    public class BookMetadataModel
    {
        private const int MaxValueLength = 500;
        private static readonly Regex DateRegex = new(@"^\s*(?:D:)?(?<year>[0-9]{4})(?:-?(?<month>[0-9]{2}))?", RegexOptions.Compiled);

        public string Title { get; set; }
        public List<string> Authors { get; set; } = new();
        public string Publisher { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }
        public string Language { get; set; }
        public string Isbn { get; set; }
        public string Asin { get; set; }
        public string Series { get; set; }
        public string SeriesIndex { get; set; }
        public int? PageCount { get; set; }

        public bool IsEmpty => Title.IsNullOrWhiteSpace() && Authors.Count == 0 && Publisher.IsNullOrWhiteSpace() && !Year.HasValue &&
                               Language.IsNullOrWhiteSpace() && Isbn == null && Asin.IsNullOrWhiteSpace() && Series.IsNullOrWhiteSpace() && !PageCount.HasValue;

        public static string Value(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return null;
            }

            value = value.Trim();

            return value.Length > MaxValueLength ? value[..MaxValueLength] : value;
        }

        public void SetDate(string value)
        {
            var match = value == null || Year.HasValue ? null : DateRegex.Match(value);

            if (match is not { Success: true })
            {
                return;
            }

            var year = int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
            var month = match.Groups["month"].Success ? int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture) : (int?)null;

            if (year < 1000 || month is < 1 or > 12)
            {
                return;
            }

            Year = year;
            Month = month;
        }

        public void AddAuthor(string value)
        {
            value = Value(value);

            if (value != null && Authors.Count < 20 && !Authors.Contains(value))
            {
                Authors.Add(value);
            }
        }

        public void SetIsbn(string value)
        {
            Isbn ??= IsbnValidator.ToIsbn13(value);
        }
    }
}
