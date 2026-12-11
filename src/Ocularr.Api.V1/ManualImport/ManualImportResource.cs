using NzbDrone.Common.Crypto;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using Ocularr.Api.V1.CustomFormats;
using Ocularr.Api.V1.Series;
using Ocularr.Api.V1.Works;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.ManualImport;

public class ManualImportResource : RestResource
{
    public string? Path { get; set; }
    public string? RelativePath { get; set; }
    public string? FolderName { get; set; }
    public string? Name { get; set; }
    public long Size { get; set; }
    public SeriesResource? Series { get; set; }
    public int? VolumeNumber { get; set; }
    public List<WorkResource> Works { get; set; } = [];
    public int? WorkFileId { get; set; }
    public bool IsChapterPart { get; set; }
    public int? ChapterPart { get; set; }
    public int? ChapterPartTotal { get; set; }
    public string? ReleaseGroup { get; set; }
    public QualityModel? Quality { get; set; }
    public List<Language> Languages { get; set; } = [];
    public int QualityWeight { get; set; }
    public string? DownloadId { get; set; }
    public List<CustomFormatResource> CustomFormats { get; set; } = [];
    public int CustomFormatScore { get; set; }
    public int IndexerFlags { get; set; }
    public ReleaseType ReleaseType { get; set; }
    public IEnumerable<ImportRejectionResource> Rejections { get; set; } = [];
    public SeriesMatchResource? SeriesMatch { get; set; }
}

public class SeriesMatchResource
{
    public IdentificationDecision Decision { get; set; }
    public double Distance { get; set; }
    public List<string> Reasons { get; set; } = [];
}

public static class ManualImportResourceMapper
{
    public static ManualImportResource ToResource(this ManualImportItem model)
    {
        var customFormats = model.CustomFormats;
        var customFormatScore = model.Series?.QualityProfile?.Value?.CalculateCustomFormatScore(customFormats) ?? 0;

        return new ManualImportResource
        {
            Id = HashConverter.GetHashInt31(model.Path),
            Path = model.Path,
            RelativePath = model.RelativePath,
            FolderName = model.FolderName,
            Name = model.Name,
            Size = model.Size,
            Series = model.Series?.ToResource(),
            VolumeNumber = model.VolumeNumber,
            Works = model.Works?.ToResource() ?? [],
            WorkFileId = model.WorkFileId,
            IsChapterPart = model.IsChapterPart,
            ChapterPart = model.ChapterPart,
            ChapterPartTotal = model.ChapterPartTotal,
            ReleaseGroup = model.ReleaseGroup,
            Quality = model.Quality,
            Languages = model.Languages,
            CustomFormats = customFormats.ToResource(false),
            CustomFormatScore = customFormatScore,

            // QualityWeight
            DownloadId = model.DownloadId,
            IndexerFlags = model.IndexerFlags,
            ReleaseType = model.ReleaseType,
            Rejections = model.Rejections.Select(r => r.ToResource()),
            SeriesMatch = model.SeriesMatch == null ? null : new SeriesMatchResource
            {
                Decision = model.SeriesMatch.Decision,
                Distance = model.SeriesMatch.Distance?.NormalizedDistance() ?? 1.0,
                Reasons = model.SeriesMatch.Reasons
            }
        };
    }

    public static List<ManualImportResource> ToResource(this IEnumerable<ManualImportItem> models)
    {
        return models.Select(ToResource).ToList();
    }
}

public class ImportRejectionResource
{
    public ImportRejectionReason Reason { get; set; }
    public string? Message { get; set; }
    public RejectionType Type { get; set; }
}

public static class ImportRejectionResourceMapper
{
    public static ImportRejectionResource ToResource(this ImportRejection rejection)
    {
        return new ImportRejectionResource
        {
            Reason = rejection.Reason,
            Message = rejection.Message,
            Type = rejection.Type
        };
    }
}
