using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.ChapterFiles
{
    public class ChapterFileResource : RestResource
    {
        public int SeriesId { get; set; }
        public int VolumeNumber { get; set; }
        public string? RelativePath { get; set; }
        public string? Path { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
        public string? SceneName { get; set; }
        public string? ReleaseGroup { get; set; }
        public List<Language> Languages { get; set; } = [];
        public QualityModel? Quality { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public int? IndexerFlags { get; set; }
        public ReleaseType? ReleaseType { get; set; }
        public MediaInfoResource? MediaInfo { get; set; }

        public bool QualityCutoffNotMet { get; set; }
        public bool IsSplitPart { get; set; }
        public int? SplitPart { get; set; }
        public int? SplitTotal { get; set; }
    }

    public static class ChapterFileResourceMapper
    {
        public static ChapterFileResource ToResource(this ChapterFile model, NzbDrone.Core.Comic.Series series, IUpgradableSpecification upgradableSpecification, ICustomFormatCalculationService formatCalculationService)
        {
            model.Series = series;
            var customFormats = formatCalculationService?.ParseCustomFormat(model, model.Series) ?? [];
            var customFormatScore = series.QualityProfile?.Value?.CalculateCustomFormatScore(customFormats) ?? 0;

            return new ChapterFileResource
            {
                Id = model.Id,

                SeriesId = model.SeriesId,
                VolumeNumber = model.VolumeNumber,
                RelativePath = model.RelativePath,
                Path = Path.Combine(series.Path, model.RelativePath),
                Size = model.Size,
                DateAdded = model.DateAdded,
                SceneName = model.SceneName,
                ReleaseGroup = model.ReleaseGroup,
                Languages = model.Languages,
                Quality = model.Quality,
                MediaInfo = model.MediaInfo.ToResource(model.SceneName),
                QualityCutoffNotMet = upgradableSpecification.QualityCutoffNotMet(series.QualityProfile!.Value, model.Quality),
                CustomFormats = customFormats.ToResource(false),
                CustomFormatScore = customFormatScore,
                IndexerFlags = (int)model.IndexerFlags,
                ReleaseType = model.ReleaseType,
                IsSplitPart = model.IsSplitPart,
                SplitPart = model.SplitPart,
                SplitTotal = model.SplitTotal,
            };
        }
    }
}
