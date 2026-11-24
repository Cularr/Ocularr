using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace NzbDrone.Core.MediaFiles.BookMetadata
{
    public static class IsbnValidator
    {
        private static readonly Regex PrefixRegex = new(@"^\s*(?:urn:)?isbn(?:-1[03])?[:\s]*", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SeparatorRegex = new(@"[- ]", RegexOptions.Compiled);

        public static string Clean(string value)
        {
            return value == null ? null : SeparatorRegex.Replace(PrefixRegex.Replace(value.Trim(), string.Empty), string.Empty).ToUpperInvariant();
        }

        public static string ToIsbn13(string value)
        {
            var clean = Clean(value);

            if (clean == null || clean.Length > 32)
            {
                return null;
            }

            if (IsValidIsbn10(clean))
            {
                var isbn = "978" + clean[..9];

                return isbn + GetGtinCheckDigit(isbn);
            }

            return clean.Length == 13 && (clean.StartsWith("978", StringComparison.Ordinal) || clean.StartsWith("979", StringComparison.Ordinal)) && IsValidGtin(clean) ? clean : null;
        }

        public static bool IsValidIsbn10(string value)
        {
            if (value == null || value.Length != 10 || !value[..9].All(char.IsAsciiDigit) || !(char.IsAsciiDigit(value[9]) || value[9] == 'X'))
            {
                return false;
            }

            var sum = 0;

            for (var i = 0; i < 10; i++)
            {
                var digit = value[i] == 'X' ? 10 : value[i] - '0';
                sum += digit * (10 - i);
            }

            return sum % 11 == 0;
        }

        public static bool IsValidGtin(string value)
        {
            if (value == null || value.Length is not (8 or 12 or 13 or 14) || !value.All(char.IsAsciiDigit))
            {
                return false;
            }

            return GetGtinCheckDigit(value[..^1]) == value[^1];
        }

        private static char GetGtinCheckDigit(string value)
        {
            var sum = 0;

            for (var i = 0; i < value.Length; i++)
            {
                var digit = value[value.Length - 1 - i] - '0';
                sum += i % 2 == 0 ? digit * 3 : digit;
            }

            return (char)('0' + ((10 - (sum % 10)) % 10));
        }
    }
}
