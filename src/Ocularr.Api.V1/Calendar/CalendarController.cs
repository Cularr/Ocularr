using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Works;
using NzbDrone.SignalR;
using Ocularr.Api.V1.Works;
using Ocularr.Http;

namespace Ocularr.Api.V1.Calendar
{
    [V1ApiController]
    public class CalendarController : WorkControllerWithSignalR
    {
        private readonly ITagService _tagService;

        public CalendarController(IBroadcastSignalRMessage signalR,
                            IWorkService workService,
                            ISeriesService seriesService,
                            IUpgradableSpecification qualityUpgradableSpecification,
                            ITagService tagService,
                            ICustomFormatCalculationService formatCalculator,
                            IMediaFileService mediaFileService,
                            IMapWorkCoversToLocal workCoverMapper)
            : base(workService, seriesService, qualityUpgradableSpecification, formatCalculator, mediaFileService, workCoverMapper, signalR)
        {
            _tagService = tagService;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<WorkResource>> GetCalendar(DateTime? start, DateTime? end, bool includeUnmonitored = false, bool includeSpecials = true, bool includeAllEditions = false, string tags = "", [FromQuery] CalendarSubresource[]? includeSubresources = null)
        {
            var startUse = start ?? DateTime.Today;
            var endUse = end ?? DateTime.Today.AddDays(2);
            var chapters = _workService.WorksBetweenDates(startUse, endUse, includeUnmonitored, includeSpecials, includeAllEditions);
            var seriesById = _seriesService.FindSeries(chapters.Select(e => e.SeriesId).Distinct()).ToDictionary(s => s.Id);
            var parsedTags = new List<int>();
            var result = new List<Work>();

            if (tags.IsNotNullOrWhiteSpace())
            {
                parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
            }

            foreach (var chapter in chapters)
            {
                if (!seriesById.TryGetValue(chapter.SeriesId, out var series))
                {
                    continue;
                }

                if (parsedTags.Any() && parsedTags.None(series.Tags.Contains))
                {
                    continue;
                }

                chapter.Series = series;

                result.Add(chapter);
            }

            result = result.GroupBy(w => w.Id)
                           .Select(g => WorkOwner.PickOwner(g, seriesById))
                           .ToList();

            var includeSeries = includeSubresources.Contains(CalendarSubresource.Series);
            var includeWorkFile = includeSubresources.Contains(CalendarSubresource.WorkFile);
            var includeWorkImages = includeSubresources.Contains(CalendarSubresource.Images);

            var resources = MapToResource(result, includeSeries, includeWorkFile, includeWorkImages);

            return TypedResults.Ok(resources.OrderBy(e => e.ReleaseDateUtc).ToList());
        }
    }
}
