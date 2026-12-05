using System;
using System.Collections.Generic;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles
{
    public static class MediaFileExtensions
    {
        private static readonly Dictionary<string, Quality> FileExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            // WebRip/Archive formats
            { ".cbf", Quality.WebRipLQ },
            { ".pdf", Quality.WebRipLQ },
            { ".zip", Quality.WebRipLQ },
            { ".rar", Quality.WebRipLQ },
            { ".7z", Quality.WebRipLQ },
            { ".tar", Quality.WebRipLQ },
            { ".ace", Quality.ScanLQ },

            // Comic formats
            { ".cbz", Quality.ScanLQ },
            { ".cbr", Quality.ScanLQ },
            { ".cb7", Quality.ScanLQ },
            { ".cbt", Quality.ScanLQ },
            { ".cba", Quality.ScanLQ },

            // Digital formats
            { ".epub", Quality.DigitalLQ },
            { ".mobi", Quality.DigitalLQ },
            { ".azw", Quality.DigitalLQ },
            { ".azw3", Quality.DigitalLQ },
        };

        public static HashSet<string> Extensions => new(FileExtensions.Keys, StringComparer.OrdinalIgnoreCase);

        public static HashSet<string> ArchiveExtensions => new([".cbz", ".zip", ".cbr", ".rar", ".cb7", ".7z", ".cbt", ".tar", ".cba"], StringComparer.OrdinalIgnoreCase);

        public static HashSet<string> ImageExtensions => new([".jpg", ".jpeg", ".jfif", ".jpe", ".png", ".gif", ".webp", ".avif", ".bmp", ".tiff", ".tif", ".jxl", ".jp2", ".j2k", ".heic", ".heif"], StringComparer.OrdinalIgnoreCase);

        public static Quality GetQualityForExtension(string extension)
        {
            return FileExtensions.TryGetValue(extension, out var quality) ? quality : Quality.Unknown;
        }
    }
}
