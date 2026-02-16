using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tags;
using NzbDrone.SignalR;
using Sonarr.Api.V5.Chapters;
using Sonarr.Http;

namespace Sonarr.Api.V5.Calendar
{
    [V5ApiController]
    public class CalendarController : ChapterControllerWithSignalR
    {
        private readonly ITagService _tagService;

        public CalendarController(IBroadcastSignalRMessage signalR,
                            IChapterService chapterService,
                            ISeriesService seriesService,
                            IUpgradableSpecification qualityUpgradableSpecification,
                            ITagService tagService,
                            ICustomFormatCalculationService formatCalculator,
                            IMediaFileService mediaFileService)
            : base(chapterService, seriesService, qualityUpgradableSpecification, formatCalculator, mediaFileService, signalR)
        {
            _tagService = tagService;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<ChapterResource>> GetCalendar(DateTime? start, DateTime? end, bool includeUnmonitored = false, bool includeSpecials = true, string tags = "", [FromQuery] CalendarSubresource[]? includeSubresources = null)
        {
            var startUse = start ?? DateTime.Today;
            var endUse = end ?? DateTime.Today.AddDays(2);
            var chapters = _chapterService.ChaptersBetweenDates(startUse, endUse, includeUnmonitored, includeSpecials);
            var allSeries = _seriesService.GetAllSeries();
            var parsedTags = new List<int>();
            var result = new List<Chapter>();

            if (tags.IsNotNullOrWhiteSpace())
            {
                parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
            }

            foreach (var chapter in chapters)
            {
                var series = allSeries.SingleOrDefault(s => s.Id == chapter.SeriesId);

                if (series == null)
                {
                    continue;
                }

                if (parsedTags.Any() && parsedTags.None(series.Tags.Contains))
                {
                    continue;
                }

                result.Add(chapter);
            }

            var includeSeries = includeSubresources.Contains(CalendarSubresource.Series);
            var includeChapterFile = includeSubresources.Contains(CalendarSubresource.ChapterFile);
            var includeChapterImages = includeSubresources.Contains(CalendarSubresource.Images);

            var resources = MapToResource(result, includeSeries, includeChapterFile, includeChapterImages);

            return TypedResults.Ok(resources.OrderBy(e => e.ReleaseDateUtc).ToList());
        }
    }
}
