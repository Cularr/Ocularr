using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.LANraragi
{
    public static class LANraragiTags
    {
        private static readonly HashSet<string> OwnedNamespaces = new(StringComparer.OrdinalIgnoreCase)
        {
            "series",
            "group",
            "artist",
            "source",
            "character",
            "publisher",
            "language"
        };

        public static string Merge(string existing, ComicTag tag)
        {
            var tags = Build(tag);
            var known = new HashSet<string>(tags, StringComparer.OrdinalIgnoreCase);

            foreach (var userTag in Split(existing))
            {
                if (!OwnedNamespaces.Contains(GetNamespace(userTag)) && known.Add(userTag))
                {
                    tags.Add(userTag);
                }
            }

            return tags.Join(", ");
        }

        public static bool AreEqual(string tags, string otherTags)
        {
            return new HashSet<string>(Split(tags), StringComparer.OrdinalIgnoreCase).SetEquals(Split(otherTags));
        }

        public static bool Contains(string tags, string tag)
        {
            return Split(tags).Contains(tag, StringComparer.OrdinalIgnoreCase);
        }

        private static List<string> Build(ComicTag tag)
        {
            var tags = new List<string>();

            AddNamespaced(tags, "series", tag.Series);
            AddNamespaced(tags, "group", tag.Writer);
            AddNamespaced(tags, "artist", tag.Penciller);
            AddNamespaced(tags, "source", tag.Links.Join(","));
            AddNamespaced(tags, "character", tag.Characters);
            AddNamespaced(tags, "publisher", tag.Publisher);
            AddNamespaced(tags, "language", tag.LanguageISO);

            tags.AddRange(Split(tag.Genre));
            tags.AddRange(Split(tag.Tags));

            return tags.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static void AddNamespaced(List<string> tags, string name, string values)
        {
            tags.AddRange(Split(values).Select(v => $"{name}:{v}"));
        }

        private static IEnumerable<string> Split(string tags)
        {
            return (tags ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static string GetNamespace(string tag)
        {
            var index = tag.IndexOf(':');

            return index > 0 ? tag[..index].Trim() : string.Empty;
        }
    }
}
