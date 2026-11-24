using System;
using System.Collections.Generic;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles
{
    public static class MediaFileExtensions
    {
        private static readonly Dictionary<string, Quality> _fileExtensions;

        private static readonly HashSet<string> _imageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp", ".avif", ".bmp", ".tiff", ".tif", ".jxl"
        };

        private static readonly HashSet<string> _archiveExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".cbz", ".zip", ".cbr", ".rar", ".cb7", ".7z", ".cbt", ".tar", ".cba"
        };

        static MediaFileExtensions()
        {
            _fileExtensions = new Dictionary<string, Quality>(StringComparer.OrdinalIgnoreCase)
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
        }

        public static HashSet<string> Extensions => new HashSet<string>(_fileExtensions.Keys, StringComparer.OrdinalIgnoreCase);

        public static HashSet<string> ArchiveExtensions => new HashSet<string>(_archiveExtensions, StringComparer.OrdinalIgnoreCase);

        public static HashSet<string> ImageExtensions => new HashSet<string>(_imageExtensions, StringComparer.OrdinalIgnoreCase);

        public static Quality GetQualityForExtension(string extension)
        {
            return _fileExtensions.TryGetValue(extension, out var quality) ? quality : Quality.Unknown;
        }
    }
}
