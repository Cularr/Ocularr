using System.Collections.Generic;
using System.Xml.Linq;

namespace NzbDrone.Core.MediaFiles
{
    /// <summary>
    /// Page type values from the ComicInfo v2.0 spec.
    /// </summary>
    public enum ComicPageType
    {
        FrontCover,
        InnerCover,
        Roundup,
        Story,
        Advertisement,
        Editorial,
        Letters,
        Preview,
        BackCover,
        Other,
        Deleted
    }

    /// <summary>
    /// Per-page metadata from the ComicInfo v2.0 &lt;Pages&gt; element.
    /// </summary>
    public class ComicPageInfo
    {
        public int Image { get; set; }
        public ComicPageType Type { get; set; } = ComicPageType.Story;
        public bool DoublePage { get; set; }
        public long ImageSize { get; set; }
        public string Key { get; set; }
        public string Bookmark { get; set; }
        public int ImageWidth { get; set; } = -1;
        public int ImageHeight { get; set; } = -1;
    }

    /// <summary>
    /// Full ComicInfo.xml DTO. Fields from the ComicInfo standard.
    /// Reference: https://anansi-project.github.io/docs/comicinfo/schemas/v2.1
    /// </summary>
    public class ComicInfoModel
    {
        public string Series { get; set; }
        public string Number { get; set; }       // decimal string e.g. "12.5"
        public int? Volume { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }
        public int? Day { get; set; }
        public string Writer { get; set; }       // comma-separated
        public string Penciller { get; set; }
        public string Inker { get; set; }
        public string Colorist { get; set; }
        public string Letterer { get; set; }
        public string CoverArtist { get; set; }
        public string Editor { get; set; }
        public string Translator { get; set; }
        public string Publisher { get; set; }
        public string Genre { get; set; }
        public int PageCount { get; set; }
        public string LanguageISO { get; set; }
        public string Format { get; set; }       // "Digital", "WebRip", "Retail"
        public string BlackAndWhite { get; set; } // "Unknown", "Yes", "No"
        public string Manga { get; set; }        // "Unknown", "Yes", "YesAndRightToLeft", "No"
        public string ScanInformation { get; set; }
        public string AgeRating { get; set; }
        public string StoryArc { get; set; }
        public int? StoryArcNumber { get; set; }
        public string GTIN { get; set; }         // ISBN/barcode
        public string Web { get; set; }          // URL reference
        public string Notes { get; set; }
        public string Characters { get; set; }
        public string Teams { get; set; }
        public string Locations { get; set; }
        public string AlternateSeries { get; set; }
        public string LocalizedSeries { get; set; }
        public int? AlternateNumber { get; set; }
        public int? AlternateCount { get; set; }
        public int? Count { get; set; }          // Total number of issues in series
        public string Imprint { get; set; }
        public string SeriesGroup { get; set; }
        public string Tags { get; set; }                  // comma-separated tags
        public string MainCharacterOrTeam { get; set; }   // single value
        public decimal? CommunityRating { get; set; }     // 0.0 to 5.0
        public string Review { get; set; }
        public List<ComicPageInfo> Pages { get; set; }
        public List<XElement> OtherElements { get; set; }
    }
}
