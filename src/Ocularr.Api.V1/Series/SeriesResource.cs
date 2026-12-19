using System.Text.Json.Serialization;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using Ocularr.Http.REST;
using Swashbuckle.AspNetCore.Annotations;

namespace Ocularr.Api.V1.Series;

public class SeriesResource : RestResource
{
    public string? Title { get; set; }
    public List<AlternateTitleResource>? AlternateTitles { get; set; }
    public string? SortTitle { get; set; }
    public SeriesStatusType Status { get; set; }
    public bool Ended => Status is SeriesStatusType.Completed or SeriesStatusType.Cancelled;
    public string? ProfileName { get; set; }
    public string? Overview { get; set; }
    public DateTime? NextReleasing { get; set; }
    public DateTime? PreviousReleasing { get; set; }
    public List<SeriesPublisherResource> Publishers { get; set; } = [];
    public string? ChapterTerm { get; set; }
    public List<CreatorResource> Creators { get; set; } = [];
    public ReleaseSchedule ReleaseSchedule { get; set; }
    public SeriesType SeriesType { get; set; }
    public List<MediaCover>? Images { get; set; }
    public Language? Language { get; set; }
    public Language? OriginalLanguage { get; set; }
    public string? RemotePoster { get; set; }
    public List<VolumeResource> Volumes { get; set; } = [];
    public List<CollectionResource> Collections { get; set; } = [];
    public List<SeriesTranslationResource> Translations { get; set; } = [];
    public int? SelectedCollectionId { get; set; }
    public int Year { get; set; }
    public string? Path { get; set; }
    public string? PendingPath { get; set; }
    public int QualityProfileId { get; set; }
    public int EditionProfileId { get; set; }
    public bool VolumeFolder { get; set; }
    public bool EditionFolder { get; set; }
    public NewItemMonitorTypes MonitorNewItems { get; set; }
    public int PagesPerChapter { get; set; }
    public Guid ForeignSeriesId { get; set; }
    public List<ExternalLink> ExternalLinks { get; set; } = [];
    public DateTime? FirstReleased { get; set; }
    public DateTime? LastReleased { get; set; }
    public Order Ordering { get; set; }
    public string? OriginalTitle { get; set; }
    public string? MainTitle { get; set; }
    public string? MainOverview { get; set; }
    public string? CleanTitle { get; set; }
    public string? CleanOriginalTitle { get; set; }
    public string? TitleSlug { get; set; }
    public string? RootFolderPath { get; set; }
    public string? Folder { get; set; }
    public List<string> FolderOptions { get; set; } = [];
    public List<SeriesFolderResource> Folders { get; set; } = [];
    public string? ContentRating { get; set; }
    public List<string>? Genres { get; set; }
    public string? OriginalCountry { get; set; }
    public HashSet<int>? Tags { get; set; }
    public DateTime Added { get; set; }
    public AddSeriesOptions? AddOptions { get; set; }
    public Ratings? Ratings { get; set; }
    public SeriesStatisticsResource? Statistics { get; set; }
    public bool? WorksChanged { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    [SwaggerIgnore]
    public bool? IsExcluded { get; set; }
    public IdentificationDecision? MatchDecision { get; set; }
    public double? MatchDistance { get; set; }
    public List<string>? MatchReasons { get; set; }
}

public static class SeriesResourceMapper
{
    public static SeriesResource ToResource(this NzbDrone.Core.Comic.Series model, bool includeVolumeImages = false)
    {
        return new SeriesResource
        {
            Id = model.Id,
            Title = model.Title,
            SortTitle = model.SortTitle,
            Status = model.Status,
            Overview = model.Overview,
            ChapterTerm = model.ChapterTerm,
            Publishers = model.Publishers?.Select(p => p.ToResource()).ToList() ?? new List<SeriesPublisherResource>(),
            Creators = model.Creators?.Select(c => new CreatorResource { Name = c.Name, Roles = c.Roles }).ToList() ?? new List<CreatorResource>(),
            ReleaseSchedule = model.ReleaseSchedule,
            Images = model.Images?.Select(i => new MediaCover(i.CoverType, i.RemoteUrl) { Url = i.Url }).ToList(),
            Language = model.Language ?? Language.English,
            Translations = model.Translations.ToResource(),
            Year = model.Year,
            OriginalCountry = model.OriginalCountry,
            OriginalLanguage = model.OriginalLanguage,
            Path = model.Path,
            PendingPath = model.PendingPath,
            QualityProfileId = model.QualityProfileId,
            EditionProfileId = model.EditionProfileId,
            VolumeFolder = model.VolumeFolder,
            EditionFolder = model.EditionFolder,
            MonitorNewItems = model.MonitorNewItems,
            PagesPerChapter = model.PagesPerChapter,
            ForeignSeriesId = model.ForeignSeriesId,
            ExternalLinks = model.ExternalLinks ?? new List<ExternalLink>(),
            FirstReleased = model.FirstReleased,
            LastReleased = model.LastReleased,
            SeriesType = model.SeriesType,
            Ordering = model.Ordering,
            SelectedCollectionId = model.SelectedCollectionId,
            OriginalTitle = model.OriginalTitle,
            MainTitle = model.MainTitle,
            MainOverview = model.MainOverview,
            CleanTitle = model.CleanTitle,
            CleanOriginalTitle = model.CleanOriginalTitle,
            TitleSlug = model.TitleSlug,
            ContentRating = model.ContentRating,
            Genres = model.Genres,
            Tags = model.Tags,
            Added = model.Added,
            AddOptions = model.AddOptions,
            Ratings = model.Ratings
        };
    }

    public static NzbDrone.Core.Comic.Series ToModel(this SeriesResource resource)
    {
        return new NzbDrone.Core.Comic.Series
        {
            Id = resource.Id,
            Title = resource.Title,
            SortTitle = resource.SortTitle,
            Status = resource.Status,
            Overview = resource.Overview,
            ChapterTerm = resource.ChapterTerm,
            Publishers = resource.Publishers?.Select(p => p.ToModel()).ToList() ?? new List<SeriesPublisher>(),
            ReleaseSchedule = resource.ReleaseSchedule,
            Images = resource.Images,
            Language = resource.Language,
            Year = resource.Year,
            OriginalLanguage = resource.OriginalLanguage,
            Path = resource.Path,
            QualityProfileId = resource.QualityProfileId,
            EditionProfileId = resource.EditionProfileId,
            VolumeFolder = resource.VolumeFolder,
            EditionFolder = resource.EditionFolder,
            MonitorNewItems = resource.MonitorNewItems,
            PagesPerChapter = resource.PagesPerChapter,
            ForeignSeriesId = resource.ForeignSeriesId,
            FirstReleased = resource.FirstReleased,
            SeriesType = resource.SeriesType,
            SelectedCollectionId = resource.SelectedCollectionId,
            CleanTitle = resource.CleanTitle,
            TitleSlug = resource.TitleSlug,
            RootFolderPath = resource.RootFolderPath,
            ContentRating = resource.ContentRating,
            Genres = resource.Genres,
            Tags = resource.Tags,
            Added = resource.Added,
            AddOptions = resource.AddOptions,
            Ratings = resource.Ratings
        };
    }

    public static NzbDrone.Core.Comic.Series ToModel(this SeriesResource resource, NzbDrone.Core.Comic.Series series)
    {
        var updatedSeries = resource.ToModel();

        series.ApplyChanges(updatedSeries);

        return series;
    }

    public static List<SeriesResource> ToResource(this IEnumerable<NzbDrone.Core.Comic.Series> series,
        bool includeVolumeImages = false)
    {
        return series.Select(s => ToResource(s, includeVolumeImages)).ToList();
    }

    public static List<NzbDrone.Core.Comic.Series> ToModel(this IEnumerable<SeriesResource> resources)
    {
        return resources.Select(ToModel).ToList();
    }

    public static void PopulateExternalLinks(this SeriesResource resource, ISeriesExternalLinkService seriesExternalLinkService)
    {
        var externalLinks = seriesExternalLinkService.GetBySeriesId(resource.Id);

        if (externalLinks == null)
        {
            return;
        }

        resource.ExternalLinks = externalLinks;
    }
}
