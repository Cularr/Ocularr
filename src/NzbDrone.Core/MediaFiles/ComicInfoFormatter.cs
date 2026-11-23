using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicInfoFormatter
    {
        /// <summary>
        /// Returns uppercase container format label: "CBZ", "CBR", "PDF", "EPUB", etc.
        /// </summary>
        public static string FormatContainerFormat(ComicMediaInfoModel info)
        {
            if (info?.ContainerFormat == null)
            {
                return "Unknown";
            }

            return info.ContainerFormat.ToUpperInvariant();
        }

        /// <summary>
        /// Returns image format inside archive: "JPEG", "PNG", "WebP", "AVIF"
        /// </summary>
        public static string FormatImageFormat(ComicMediaInfoModel info)
        {
            if (info?.ImageFormat == null)
            {
                return "Unknown";
            }

            return info.ImageFormat.ToUpperInvariant();
        }

        /// <summary>
        /// Returns color space label: "Color", "Grayscale", "CMYK", etc.
        /// </summary>
        public static string FormatColorSpace(ComicMediaInfoModel info)
        {
            if (info == null)
            {
                return "Unknown";
            }

            return info.ColorProfile switch
            {
                ComicColorProfile.StandardRGB => "Color",
                ComicColorProfile.Grayscale => "Grayscale",
                ComicColorProfile.PartialColor => "Partial Color",
                ComicColorProfile.CMYK => "CMYK",
                ComicColorProfile.AdobeRGB => "Adobe RGB",
                ComicColorProfile.WideGamut => "Wide Gamut",
                _ => "Unknown"
            };
        }

        /// <summary>
        /// Returns a summary string for quality display in UI.
        /// Example: "CBZ / PNG / Color / 24 pages"
        /// </summary>
        public static string FormatComicSummary(ComicMediaInfoModel info)
        {
            if (info == null)
            {
                return "Unknown";
            }

            var container = FormatContainerFormat(info);
            var imageFormat = FormatImageFormat(info);
            var colorSpace = FormatColorSpace(info);
            var pageCount = info.PageCount;

            var pageText = pageCount == 1 ? "1 page" : $"{pageCount} pages";

            return $"{container} / {imageFormat} / {colorSpace} / {pageText}";
        }

        /// <summary>
        /// Returns reading direction label: "Left to Right" / "Right to Left" (manga)
        /// </summary>
        public static string FormatReadingDirection(ComicMediaInfoModel info)
        {
            if (info == null)
            {
                return "Left to Right";
            }

            return info.IsRightToLeft ? "Right to Left" : "Left to Right";
        }

        /// <summary>
        /// Returns color profile label: "Color", "Grayscale", "B/W", etc.
        /// </summary>
        public static string FormatColorProfile(ComicMediaInfoModel info)
        {
            if (info == null)
            {
                return "Unknown";
            }

            return info.ColorProfile switch
            {
                ComicColorProfile.StandardRGB => "Color",
                ComicColorProfile.Grayscale => "B&W",
                ComicColorProfile.PartialColor => "Partial Color",
                ComicColorProfile.CMYK => "CMYK",
                ComicColorProfile.AdobeRGB => "Adobe RGB",
                ComicColorProfile.WideGamut => "Wide Gamut",
                _ => "Unknown"
            };
        }

        /// <summary>
        /// Returns resolution string: "1920 x 2560"
        /// </summary>
        public static string FormatResolution(ComicMediaInfoModel info)
        {
            if (info == null || info.ImageWidth == 0 || info.ImageHeight == 0)
            {
                return "Unknown";
            }

            return $"{info.ImageWidth} x {info.ImageHeight}";
        }

        public static string FormatTranslation(ComicMediaInfoModel info)
        {
            return info?.TranslationType switch
            {
                TranslationType.Fan => "Fan",
                TranslationType.Machine => "Machine",
                _ => "Unknown"
            };
        }

        public static string FormatCoverToCoverToken(ComicMediaInfoModel info)
        {
            return info?.IsCoverToCover == true ? "c2c" : string.Empty;
        }

        public static string FormatWebtoonToken(ComicMediaInfoModel info)
        {
            return info?.IsWebtoon == true ? "Webtoon" : string.Empty;
        }

        public static string FormatUpscaledToken(ComicMediaInfoModel info)
        {
            return info?.IsUpscaled == true ? "Upscaled" : string.Empty;
        }

        public static string FormatTranslationToken(ComicMediaInfoModel info)
        {
            return info?.TranslationType switch
            {
                TranslationType.Fan => "Fan TL",
                TranslationType.Machine => "MTL",
                _ => string.Empty
            };
        }

        /// <summary>
        /// Returns creators summary for display.
        /// Example: "Writer: John Smith, Artist: Jane Doe"
        /// </summary>
        public static string FormatCreators(ComicMediaInfoModel info)
        {
            if (info == null)
            {
                return string.Empty;
            }

            var parts = new System.Collections.Generic.List<string>();

            if (info.Writers.IsNotNullOrWhiteSpace())
            {
                parts.Add($"Writer: {info.Writers}");
            }

            if (info.Pencillers.IsNotNullOrWhiteSpace())
            {
                parts.Add($"Penciller: {info.Pencillers}");
            }

            if (info.Inkers.IsNotNullOrWhiteSpace())
            {
                parts.Add($"Inker: {info.Inkers}");
            }

            if (info.Colorists.IsNotNullOrWhiteSpace())
            {
                parts.Add($"Colorist: {info.Colorists}");
            }

            if (info.Letterers.IsNotNullOrWhiteSpace())
            {
                parts.Add($"Letterer: {info.Letterers}");
            }

            if (info.CoverArtists.IsNotNullOrWhiteSpace())
            {
                parts.Add($"Cover: {info.CoverArtists}");
            }

            if (info.Translators.IsNotNullOrWhiteSpace())
            {
                parts.Add($"Translator: {info.Translators}");
            }

            return string.Join(", ", parts);
        }
    }
}
