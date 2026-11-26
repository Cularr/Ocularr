using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class ComicTagName
    {
        public string Name { get; }
        public string Language { get; }

        public ComicTagName(string name, string language)
        {
            Name = name;
            Language = language;
        }
    }

    public class ComicTag
    {
        public string Series { get; set; }
        public string Number { get; set; }
        public int? Volume { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }
        public int? Day { get; set; }
        public string Writer { get; set; }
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
        public string Format { get; set; }
        public string BlackAndWhite { get; set; }
        public string Manga { get; set; }
        public string ScanInformation { get; set; }
        public string AgeRating { get; set; }
        public string StoryArc { get; set; }
        public int? StoryArcNumber { get; set; }
        public string GTIN { get; set; }
        public List<string> Links { get; set; } = new();
        public List<string> Stories { get; set; } = new();
        public string CollectionTitle { get; set; }
        public List<ComicTagName> AlternativeNames { get; set; } = new();
        public string Notes { get; set; }
        public string Characters { get; set; }
        public string Teams { get; set; }
        public string Locations { get; set; }
        public string AlternateSeries { get; set; }
        public string LocalizedSeries { get; set; }
        public int? AlternateNumber { get; set; }
        public int? AlternateCount { get; set; }
        public int? Count { get; set; }
        public string Imprint { get; set; }
        public string SeriesGroup { get; set; }
        public string Tags { get; set; }
        public string MainCharacterOrTeam { get; set; }
        public decimal? CommunityRating { get; set; }
        public string Review { get; set; }
    }
}
