using System;
using System.Collections.Generic;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles
{
    public static class MediaFileExtensions
    {
        private static readonly Dictionary<string, Quality> _fileExtensions;

        static MediaFileExtensions()
        {
            _fileExtensions = new Dictionary<string, Quality>(StringComparer.OrdinalIgnoreCase)
            {
                // WebRip/Archive formats
                { ".cbf", Quality.WebRipSD },
                { ".pdf", Quality.WebRipSD },
                { ".zip", Quality.WebRipSD },
                { ".rar", Quality.WebRipSD },
                { ".7z", Quality.WebRipSD },
                { ".tar", Quality.WebRipSD },
                { ".ace", Quality.ScanSD },

                // Comic formats
                { ".cbz", Quality.ScanSD },
                { ".cbr", Quality.ScanSD },
                { ".cb7", Quality.ScanSD },
                { ".cbt", Quality.ScanSD },
                { ".cba", Quality.ScanSD },

                // Digital formats
                { ".epub", Quality.DigitalSD },
                { ".mobi", Quality.DigitalSD },
                { ".azw", Quality.DigitalSD },
                { ".azw3", Quality.DigitalSD },
            };
        }

        public static HashSet<string> Extensions => new HashSet<string>(_fileExtensions.Keys, StringComparer.OrdinalIgnoreCase);

        public static Quality GetQualityForExtension(string extension)
        {
            return _fileExtensions.TryGetValue(extension, out var quality) ? quality : Quality.Unknown;
        }
    }
}
