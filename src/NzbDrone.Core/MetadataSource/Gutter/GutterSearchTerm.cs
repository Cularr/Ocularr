using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NzbDrone.Core.MediaFiles.BookMetadata;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public class GutterSearchTerm
    {
        private static readonly string[] Keys = ["tag", "author", "creator", "publisher"];

        public string Query { get; private init; }
        public List<string> Tags { get; } = new();
        public List<string> Creators { get; } = new();
        public List<string> Publishers { get; } = new();

        public static bool IsMarker(string key)
        {
            return Keys.Contains(key, StringComparer.OrdinalIgnoreCase);
        }

        public static string IdRoute(string prefix, string id)
        {
            prefix = prefix.ToLowerInvariant();

            if (prefix == "isbn")
            {
                var isbn = IsbnValidator.ToIsbn13(id);

                return isbn == null ? null : $"work/isbn/{isbn}";
            }

            return IsMarker(prefix) ? null : $"{prefix}/{Uri.EscapeDataString(id)}";
        }

        public static GutterSearchTerm Parse(string term)
        {
            var filters = new Dictionary<string, List<string>>();
            var text = new StringBuilder();
            var position = 0;

            while (position < term.Length)
            {
                if (char.IsWhiteSpace(term[position]))
                {
                    position++;
                    continue;
                }

                var key = FindKey(term, position);

                if (key == null)
                {
                    var end = FindWhiteSpace(term, position);
                    text.Append(' ').Append(term, position, end - position);
                    position = end;
                    continue;
                }

                var valueStart = position + key.Length + 1;
                string value;

                if (valueStart < term.Length && term[valueStart] == '"')
                {
                    var closing = term.IndexOf('"', valueStart + 1);

                    if (closing < 0)
                    {
                        text.Append(' ').Append(term, position, term.Length - position);
                        break;
                    }

                    value = term.Substring(valueStart + 1, closing - valueStart - 1);
                    position = closing + 1;
                }
                else
                {
                    var end = FindWhiteSpace(term, valueStart);
                    value = term.Substring(valueStart, end - valueStart);
                    position = end;
                }

                value = value.Trim();

                if (value.Length > 0)
                {
                    var name = key == "author" ? "creator" : key;

                    filters.TryAdd(name, new List<string>());
                    filters[name].Add(value);
                }
            }

            var result = new GutterSearchTerm { Query = string.Join(' ', text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)) };

            result.Tags.AddRange(filters.GetValueOrDefault("tag", new List<string>()));
            result.Creators.AddRange(filters.GetValueOrDefault("creator", new List<string>()));
            result.Publishers.AddRange(filters.GetValueOrDefault("publisher", new List<string>()));

            return result;
        }

        private static string FindKey(string term, int position)
        {
            foreach (var key in Keys)
            {
                if (string.Compare(term, position, key + ":", 0, key.Length + 1, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    return key;
                }
            }

            return null;
        }

        private static int FindWhiteSpace(string term, int position)
        {
            while (position < term.Length && !char.IsWhiteSpace(term[position]))
            {
                position++;
            }

            return position;
        }
    }
}
