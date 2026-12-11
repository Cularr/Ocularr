using System.Text.Json.Serialization;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Works;
using Ocularr.Api.V1.Series;
using Ocularr.Api.V1.WorkFiles;
using Ocularr.Http.REST;
using Swashbuckle.AspNetCore.Annotations;

namespace Ocularr.Api.V1.Works
{
    public class WorkResource : RestResource
    {
        public int SeriesId { get; set; }
        public WorkKind Kind { get; set; }
        public WorkCountType CountType { get; set; }
        public decimal? Number { get; set; }
        public string? NumberLabel { get; set; }
        public int? VolumeNumber { get; set; }
        public int? AbsoluteNumber { get; set; }
        public bool InEdition { get; set; }
        public bool InMonitoredEdition { get; set; }
        public string? Title { get; set; }
        public string? ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public int? PageCount { get; set; }
        public string? Isbn { get; set; }
        public string? Overview { get; set; }
        public WorkFileState FileState { get; set; }
        public bool HasFile { get; set; }
        public bool Monitored { get; set; }
        public List<int> WorkFileIds { get; set; } = [];
        public List<WorkFileResource>? WorkFiles { get; set; }
        public List<int> ParentWorkIds { get; set; } = [];
        public List<LinkedSeriesResource> LinkedSeries { get; set; } = [];
        public DateTime? EndTime { get; set; }
        public DateTime? GrabDate { get; set; }
        public SeriesResource? Series { get; set; }
        public List<MediaCover>? Images { get; set; }

        public bool IsPartiallyImported { get; set; }
        public int? ExpectedChapterPartTotal { get; set; }
        public int ImportedChapterParts { get; set; }

        // Hiding this so people don't think its usable (only used to set the initial state)
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [SwaggerIgnore]
        public bool Grabbed { get; set; }
    }

    public class LinkedSeriesResource
    {
        public int SeriesId { get; set; }
        public string? Title { get; set; }
        public string? TitleSlug { get; set; }
    }

    public static class WorkResourceMapper
    {
        public static WorkResource ToResource(this Work model)
        {
            return new WorkResource
            {
                Id = model.Id,

                SeriesId = model.SeriesId,
                Kind = model.Kind,
                CountType = model.CountType,
                Number = model.Number,
                NumberLabel = model.NumberLabel,
                VolumeNumber = model.VolumeNumber,
                AbsoluteNumber = model.AbsoluteNumber,
                InEdition = model.InEdition,
                InMonitoredEdition = model.InMonitoredEdition,
                Title = model.Title,
                ReleaseDate = model.ReleaseDate,
                ReleaseDateUtc = model.ReleaseDateUtc,
                PageCount = model.PageCount,
                Isbn = model.Isbn,
                Overview = model.Overview,
                LastSearchTime = model.LastSearchTime,

                FileState = model.FileState,
                HasFile = model.HasFile,
                Monitored = model.Monitored
            };
        }

        public static List<WorkResource> ToResource(this IEnumerable<Work> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
