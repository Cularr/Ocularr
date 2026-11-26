using System.Text.Json.Serialization;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public class ComicMediaInfoModel : IEmbeddedDocument
    {
        public int SchemaRevision { get; set; }

        public string ContainerFormat { get; set; }
        public bool IsEncrypted { get; set; }
        public int PageCount { get; set; }

        public string ImageFormat { get; set; }
        public int ImageWidth { get; set; }
        public int ImageHeight { get; set; }
        public ComicColorProfile ColorProfile { get; set; }
        public int? JpegQuality { get; set; }
        public TranslationType TranslationType { get; set; }
        public bool IsUpscaled { get; set; }
        public bool IsCoverToCover { get; set; }

        public QualitySource QualitySource { get; set; }

        public string Title { get; set; }
        public string LanguageISO { get; set; }
        public string Publisher { get; set; }
        public string ContentRating { get; set; }
        public string StoryArc { get; set; }
        public string ScanInformation { get; set; }
        public string ReleaseGroup { get; set; }
        public bool IsRightToLeft { get; set; }
        public bool IsWebtoon { get; set; }
        public bool IsVector { get; set; }

        public string Series { get; set; }
        public int? Volume { get; set; }
        public string Number { get; set; }

        public string Writers { get; set; }
        public string Pencillers { get; set; }
        public string Inkers { get; set; }
        public string Colorists { get; set; }
        public string Letterers { get; set; }
        public string CoverArtists { get; set; }
        public string Translators { get; set; }

        [JsonIgnore]
        public string RawMetadata { get; set; }
    }
}
