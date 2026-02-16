using System.Text.Json.Serialization;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaCover;
using Sonarr.Api.V5.ChapterFiles;
using Sonarr.Api.V5.Series;
using Sonarr.Http.REST;
using Swashbuckle.AspNetCore.Annotations;

namespace Sonarr.Api.V5.Chapters
{
    public class ChapterResource : RestResource
    {
        public int SeriesId { get; set; }
        public int BakaId { get; set; }
        public int ChapterFileId { get; set; }
        public int VolumeNumber { get; set; }
        public int ChapterNumber { get; set; }
        public string? Title { get; set; }
        public string? ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public int PageCount { get; set; }
        public string? FinaleType { get; set; }
        public string? Overview { get; set; }
        public ChapterFileResource? ChapterFile { get; set; }
        public bool HasFile { get; set; }
        public bool Monitored { get; set; }
        public int? AbsoluteChapterNumber { get; set; }
        public int? SceneAbsoluteChapterNumber { get; set; }
        public int? SceneChapterNumber { get; set; }
        public int? SceneVolumeNumber { get; set; }
        public bool UnverifiedSceneNumbering { get; set; }
        public DateTime? EndTime { get; set; }
        public DateTime? GrabDate { get; set; }
        public SeriesResource? Series { get; set; }
        public List<MediaCover>? Images { get; set; }

        public bool IsPartiallyImported { get; set; }
        public int? ExpectedSplitTotal { get; set; }
        public int ImportedSplitParts { get; set; }

        // Hiding this so people don't think its usable (only used to set the initial state)
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [SwaggerIgnore]
        public bool Grabbed { get; set; }
    }

    public static class ChapterResourceMapper
    {
        public static ChapterResource ToResource(this Chapter model)
        {
            return new ChapterResource
            {
                Id = model.Id,

                SeriesId = model.SeriesId,
                BakaId = model.BakaId,
                ChapterFileId = model.ChapterFileId,
                VolumeNumber = model.VolumeNumber,
                ChapterNumber = model.ChapterNumber,
                Title = model.Title,
                ReleaseDate = model.ReleaseDate,
                ReleaseDateUtc = model.ReleaseDateUtc,
                PageCount = model.PageCount,
                FinaleType = model.FinaleType,
                Overview = model.Overview,
                LastSearchTime = model.LastSearchTime,

                // ChapterFile

                HasFile = model.HasFile,
                Monitored = model.Monitored,
                AbsoluteChapterNumber = model.AbsoluteChapterNumber,
                SceneAbsoluteChapterNumber = model.SceneAbsoluteChapterNumber,
                SceneChapterNumber = model.SceneChapterNumber,
                SceneVolumeNumber = model.SceneVolumeNumber,
                UnverifiedSceneNumbering = model.UnverifiedSceneNumbering,

                // Series = model.Series.MapToResource(),
            };
        }

        public static List<ChapterResource> ToResource(this IEnumerable<Chapter> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
