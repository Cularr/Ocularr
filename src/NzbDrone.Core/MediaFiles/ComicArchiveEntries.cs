using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicArchiveEntries
    {
        public const long MaxXmlEntryBytes = 256 * 1024;

        private static readonly HashSet<string> IgnoredEntryPatterns = new(StringComparer.OrdinalIgnoreCase)
        {
            "__macosx", ".ds_store", "thumbs.db", "desktop.ini"
        };

        public static string GetPartialPath(string path)
        {
            var suffix = "." + Guid.NewGuid().ToString("N") + ".partial";
            var fileName = Path.GetFileName(path).Truncate(LongPathSupport.MaxFileNameLength - suffix.Length);

            return Path.Combine(Path.GetDirectoryName(path), fileName + suffix);
        }

        public static bool IsImageEntry(string entryKey)
        {
            if (entryKey.IsNullOrWhiteSpace())
            {
                return false;
            }

            if (IsIgnoredEntry(entryKey))
            {
                return false;
            }

            var fileName = GetEntryFileName(entryKey);

            if (fileName.Length == 0 || fileName.StartsWith('.'))
            {
                return false;
            }

            var extension = Path.GetExtension(fileName);
            return MediaFileExtensions.ImageExtensions.Contains(extension);
        }

        public static bool IsIgnoredEntry(string entryKey)
        {
            var lowerKey = entryKey.ToLowerInvariant();

            return IgnoredEntryPatterns.Any(p => lowerKey.Contains(p));
        }

        public static string GetEntryFileName(string entryKey)
        {
            if (entryKey.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var idx = entryKey.LastIndexOfAny(['/', '\\']);
            return idx >= 0 ? entryKey[(idx + 1)..] : entryKey;
        }
    }
}
