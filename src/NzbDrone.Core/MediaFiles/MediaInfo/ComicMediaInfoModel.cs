using System.Text.Json.Serialization;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public class ComicMediaInfoModel : IEmbeddedDocument
    {
        public int SchemaRevision { get; set; }

        // Container
        public string ContainerFormat { get; set; }       // "cbz", "cbr", "pdf", "epub"
        public int PageCount { get; set; }                // from ComicInfo.xml / PDF / EPUB spine

        // Image properties from sampling (uses majority voting across samples, skips cover for dimensions)
        public string ImageFormat { get; set; }           // "JPEG", "PNG", "WebP", "AVIF" - majority format across samples
        public int ImageWidth { get; set; }               // px width of first page
        public int ImageHeight { get; set; }              // px height of first page
        public ComicColorProfile ColorProfile { get; set; } // Grayscale / StandardRGB / CMYK

        // Quality source hint (from ComicInfo.xml <Format> or <ScanInformation>)
        public QualitySource QualitySource { get; set; }  // feeds AugmentQualityFromMediaInfo

        // Metadata from ComicInfo.xml / EPUB OPF / PDF info
        public string Title { get; set; }
        public string LanguageISO { get; set; }
        public string Publisher { get; set; }
        public string ContentRating { get; set; }
        public string StoryArc { get; set; }
        public string ScanInformation { get; set; }       // raw scan group info string
        public bool IsRightToLeft { get; set; }           // from ComicInfo <Manga>YesAndRightToLeft

        // Creators (comma-separated per role — split into list at display time)
        public string Writers { get; set; }
        public string Pencillers { get; set; }
        public string Inkers { get; set; }
        public string Colorists { get; set; }
        public string Letterers { get; set; }
        public string CoverArtists { get; set; }
        public string Translators { get; set; }

        [JsonIgnore]
        public string RawMetadata { get; set; }           // raw ComicInfo.xml content for debugging
    }
}
