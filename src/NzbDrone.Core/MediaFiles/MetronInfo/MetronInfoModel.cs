using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles.MetronInfo
{
    public class MetronInfoModel
    {
        public MetronInfoModel()
        {
            Ids = new List<MetronInfoId>();
            Stories = new List<MetronInfoStory>();
            Prices = new List<MetronInfoPrice>();
            Genres = new List<MetronInfoResource>();
            Tags = new List<MetronInfoResource>();
            Arcs = new List<MetronInfoArc>();
            Characters = new List<MetronInfoResource>();
            Teams = new List<MetronInfoResource>();
            Universes = new List<MetronInfoUniverse>();
            Locations = new List<MetronInfoResource>();
            Reprints = new List<MetronInfoResource>();
            Urls = new List<MetronInfoUrl>();
            Credits = new List<MetronInfoCredit>();
        }

        public List<MetronInfoId> Ids { get; set; }
        public MetronInfoPublisher Publisher { get; set; }
        public MetronInfoSeries Series { get; set; }
        public string MangaVolume { get; set; }
        public int? MangaVolumeNumber => int.TryParse(MangaVolume?.Split('-')[0].Trim(), out var volume) ? volume : null;
        public string CollectionTitle { get; set; }
        public string Title => CollectionTitle.IsNotNullOrWhiteSpace() ? CollectionTitle : Stories?.Count == 1 ? Stories[0].Title : null;
        public string Number { get; set; }
        public string AlternativeNumber { get; set; }
        public List<MetronInfoStory> Stories { get; set; }
        public string Summary { get; set; }
        public string Notes { get; set; }
        public List<MetronInfoPrice> Prices { get; set; }
        public DateTime? CoverDate { get; set; }
        public DateTime? StoreDate { get; set; }
        public int PageCount { get; set; }
        public List<MetronInfoResource> Genres { get; set; }
        public List<MetronInfoResource> Tags { get; set; }
        public List<MetronInfoArc> Arcs { get; set; }
        public List<MetronInfoResource> Characters { get; set; }
        public List<MetronInfoResource> Teams { get; set; }
        public List<MetronInfoUniverse> Universes { get; set; }
        public List<MetronInfoResource> Locations { get; set; }
        public List<MetronInfoResource> Reprints { get; set; }
        public string ISBN { get; set; }
        public string UPC { get; set; }
        public MetronAgeRating AgeRating { get; set; }
        public MetronInfoCommunityRating CommunityRating { get; set; }
        public List<MetronInfoUrl> Urls { get; set; }
        public List<MetronInfoCredit> Credits { get; set; }
        public DateTime? LastModified { get; set; }
    }

    public class MetronInfoId
    {
        public string Source { get; set; }
        public string Value { get; set; }
        public bool IsPrimary { get; set; }
    }

    public class MetronInfoPublisher
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public MetronInfoResource Imprint { get; set; }
    }

    public class MetronInfoSeries
    {
        public MetronInfoSeries()
        {
            AlternativeNames = new List<MetronInfoAlternativeName>();
        }

        public string Id { get; set; }
        public string Language { get; set; }
        public string Name { get; set; }
        public string SortName { get; set; }
        public int? Volume { get; set; }
        public string Format { get; set; }
        public int? StartYear { get; set; }
        public int? EndYear { get; set; }
        public string Status { get; set; }
        public int? IssueCount { get; set; }
        public int? VolumeCount { get; set; }
        public List<MetronInfoAlternativeName> AlternativeNames { get; set; }
        public string Summary { get; set; }
    }

    public class MetronInfoAlternativeName
    {
        public string Id { get; set; }
        public string Language { get; set; }
        public string Name { get; set; }
    }

    public class MetronInfoResource
    {
        public string Id { get; set; }
        public string Value { get; set; }
    }

    public class MetronInfoStory
    {
        public string Id { get; set; }
        public string Title { get; set; }
    }

    public class MetronInfoArc
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int? Number { get; set; }
    }

    public class MetronInfoUniverse
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Designation { get; set; }
    }

    public class MetronInfoPrice
    {
        public string Country { get; set; }
        public decimal Value { get; set; }
    }

    public class MetronInfoCommunityRating
    {
        public decimal AverageRating { get; set; }
        public int? RatingCount { get; set; }
    }

    public class MetronInfoUrl
    {
        public string Url { get; set; }
        public bool IsPrimary { get; set; }
    }

    public class MetronInfoCredit
    {
        public MetronInfoCredit()
        {
            Roles = new List<MetronInfoRole>();
        }

        public MetronInfoResource Creator { get; set; }
        public List<MetronInfoRole> Roles { get; set; }
    }

    public class MetronInfoRole
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }

    public enum MetronAgeRating
    {
        Unknown,
        Everyone,
        Teen,
        TeenPlus,
        Mature,
        Explicit,
        Adult
    }

    public static class MetronInformationSource
    {
        public const string AniList = "AniList";
        public const string ComicVine = "Comic Vine";
        public const string GrandComicsDatabase = "Grand Comics Database";
        public const string Kitsu = "Kitsu";
        public const string MangaDex = "MangaDex";
        public const string MangaUpdates = "MangaUpdates";
        public const string Marvel = "Marvel";
        public const string Metron = "Metron";
        public const string MyAnimeList = "MyAnimeList";
        public const string LeagueOfComicGeeks = "League of Comic Geeks";
    }

    public static class MetronSeriesStatus
    {
        public const string Cancelled = "Cancelled";
        public const string Completed = "Completed";
        public const string Hiatus = "Hiatus";
        public const string Ongoing = "Ongoing";
    }

    public static class MetronSeriesFormat
    {
        public const string Annual = "Annual";
        public const string DigitalChapter = "Digital Chapter";
        public const string GraphicNovel = "Graphic Novel";
        public const string Hardcover = "Hardcover";
        public const string LimitedSeries = "Limited Series";
        public const string Omnibus = "Omnibus";
        public const string OneShot = "One-Shot";
        public const string SingleIssue = "Single Issue";
        public const string TradePaperback = "Trade Paperback";
    }

    public static class MetronRoleValues
    {
        public const string Writer = "Writer";
        public const string Script = "Script";
        public const string Story = "Story";
        public const string Plot = "Plot";
        public const string Interviewer = "Interviewer";
        public const string Artist = "Artist";
        public const string Penciller = "Penciller";
        public const string Breakdowns = "Breakdowns";
        public const string Illustrator = "Illustrator";
        public const string Layouts = "Layouts";
        public const string Inker = "Inker";
        public const string Embellisher = "Embellisher";
        public const string Finishes = "Finishes";
        public const string InkAssists = "Ink Assists";
        public const string Colorist = "Colorist";
        public const string ColorSeparations = "Color Separations";
        public const string ColorAssists = "Color Assists";
        public const string ColorFlats = "Color Flats";
        public const string DigitalArtTechnician = "Digital Art Technician";
        public const string GrayTone = "Gray Tone";
        public const string Letterer = "Letterer";
        public const string Cover = "Cover";
        public const string Editor = "Editor";
        public const string ConsultingEditor = "Consulting Editor";
        public const string AssistantEditor = "Assistant Editor";
        public const string AssociateEditor = "Associate Editor";
        public const string GroupEditor = "Group Editor";
        public const string SeniorEditor = "Senior Editor";
        public const string ManagingEditor = "Managing Editor";
        public const string CollectionEditor = "Collection Editor";
        public const string Production = "Production";
        public const string Designer = "Designer";
        public const string LogoDesign = "Logo Design";
        public const string Translator = "Translator";
        public const string SupervisingEditor = "Supervising Editor";
        public const string ExecutiveEditor = "Executive Editor";
        public const string EditorInChief = "Editor In Chief";
        public const string President = "President";
        public const string Publisher = "Publisher";
        public const string ChiefCreativeOfficer = "Chief Creative Officer";
        public const string ExecutiveProducer = "Executive Producer";
        public const string Other = "Other";
    }
}
