using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NLog;

namespace NzbDrone.Core.MediaFiles
{
    public interface ICoMetXmlParser
    {
        ComicInfoModel Parse(Stream stream);
        ComicInfoModel Parse(string xmlContent);
    }

    // Reference: https://github.com/ajslater/comicbox/blob/main/comicbox/schemas/CoMet-v1.1.xsd
    public class CoMetXmlParser : ICoMetXmlParser
    {
        private static readonly Regex DateRegex = new(@"^(?<year>[0-9]{4})(?:-(?<month>[0-9]{2})(?:-(?<day>[0-9]{2}))?)?$", RegexOptions.Compiled);
        private static readonly Regex GtinSeparatorRegex = new(@"[- ]", RegexOptions.Compiled);

        private readonly Logger _logger;

        public CoMetXmlParser(Logger logger)
        {
            _logger = logger;
        }

        public ComicInfoModel Parse(Stream stream)
        {
            try
            {
                return ParseDocument(MetadataXml.Load(stream));
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to parse CoMet.xml from stream");
                return null;
            }
        }

        public ComicInfoModel Parse(string xmlContent)
        {
            try
            {
                return ParseDocument(MetadataXml.Load(xmlContent));
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to parse CoMet.xml from string");
                return null;
            }
        }

        private static ComicInfoModel ParseDocument(XDocument doc)
        {
            var root = doc.Root;

            if (root == null || !root.Name.LocalName.Equals("comet", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var fields = root.Elements()
                .Select(e => new { Name = e.Name.LocalName, Value = e.Value.Trim() })
                .Where(e => e.Value.Length > 0)
                .ToLookup(e => e.Name, e => e.Value, StringComparer.OrdinalIgnoreCase);

            var model = new ComicInfoModel
            {
                Title = GetString(fields, "title"),
                Series = GetString(fields, "series"),
                Number = GetString(fields, "issue"),
                Volume = GetInt(fields, "volume"),
                Summary = GetString(fields, "description"),
                Publisher = GetString(fields, "publisher"),
                PageCount = GetInt(fields, "pages") ?? 0,
                Format = GetString(fields, "format"),
                LanguageISO = GetString(fields, "language"),
                AgeRating = GetString(fields, "rating"),
                AlternateSeries = GetString(fields, "isVersionOf"),
                Genre = GetList(fields, "genre"),
                Characters = GetList(fields, "character"),
                Writer = GetList(fields, "writer"),
                Penciller = GetList(fields, "penciller"),
                Inker = GetList(fields, "inker"),
                Colorist = GetList(fields, "colorist"),
                Letterer = GetList(fields, "letterer"),
                CoverArtist = GetList(fields, "coverDesigner"),
                Editor = GetList(fields, "editor"),
                GTIN = GetGtin(GetString(fields, "identifier"))
            };

            SetDate(model, GetString(fields, "date"));

            var direction = GetString(fields, "readingDirection");

            if (string.Equals(direction, "rtl", StringComparison.OrdinalIgnoreCase))
            {
                model.Manga = "YesAndRightToLeft";
            }
            else if (string.Equals(direction, "ltr", StringComparison.OrdinalIgnoreCase))
            {
                model.Manga = "No";
            }

            return model;
        }

        private static string GetString(ILookup<string, string> fields, string name)
        {
            return fields[name].FirstOrDefault();
        }

        private static string GetList(ILookup<string, string> fields, string name)
        {
            var values = fields[name].ToList();

            return values.Count == 0 ? null : string.Join(", ", values);
        }

        private static int? GetInt(ILookup<string, string> fields, string name)
        {
            return int.TryParse(GetString(fields, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
        }

        private static void SetDate(ComicInfoModel model, string date)
        {
            var match = date == null ? null : DateRegex.Match(date);

            if (match is not { Success: true })
            {
                return;
            }

            var year = int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
            var month = match.Groups["month"].Success ? int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture) : (int?)null;
            var day = match.Groups["day"].Success ? int.Parse(match.Groups["day"].Value, CultureInfo.InvariantCulture) : (int?)null;

            if (year < 1 || month is < 1 or > 12 || (day.HasValue && (day < 1 || day > DateTime.DaysInMonth(year, month.Value))))
            {
                return;
            }

            model.Year = year;
            model.Month = month;
            model.Day = day;
        }

        private static string GetGtin(string identifier)
        {
            if (identifier == null)
            {
                return null;
            }

            var value = GtinSeparatorRegex.Replace(identifier, string.Empty).ToUpperInvariant();

            return IsValidIsbn10(value) || IsValidGtin(value) ? value : null;
        }

        private static bool IsValidIsbn10(string value)
        {
            if (value.Length != 10 || !value[..9].All(char.IsAsciiDigit) || !(char.IsAsciiDigit(value[9]) || value[9] == 'X'))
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

        private static bool IsValidGtin(string value)
        {
            if (value.Length is not (8 or 12 or 13 or 14) || !value.All(char.IsAsciiDigit))
            {
                return false;
            }

            var sum = 0;

            for (var i = 0; i < value.Length - 1; i++)
            {
                var digit = value[value.Length - 2 - i] - '0';
                sum += i % 2 == 0 ? digit * 3 : digit;
            }

            return (10 - (sum % 10)) % 10 == value[^1] - '0';
        }
    }
}
