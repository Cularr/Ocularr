using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.SignalR;
using Sonarr.Api.V5.Chapters;
using Sonarr.Http;
using Sonarr.Http.Extensions;

namespace Sonarr.Api.V5.Wanted;

[V5ApiController("wanted/cutoff")]
public class CutoffController : ChapterControllerWithSignalR
{
    private readonly IChapterCutoffService _chapterCutoffService;

    public CutoffController(IChapterCutoffService chapterCutoffService,
                        IChapterService chapterService,
                        ISeriesService seriesService,
                        IUpgradableSpecification upgradableSpecification,
                        ICustomFormatCalculationService formatCalculator,
                        IMediaFileService mediaFileService,
                        IBroadcastSignalRMessage signalRBroadcaster)
        : base(chapterService, seriesService, upgradableSpecification, formatCalculator, mediaFileService, signalRBroadcaster)
    {
        _chapterCutoffService = chapterCutoffService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<ChapterResource>> GetCutoffUnmetChapters(
        [FromQuery] PagingRequestResource paging,
        [FromQuery] bool monitored = true,
        [FromQuery] List<int>? seriesIds = null,
        [FromQuery] List<int>? qualityProfileIds = null,
        [FromQuery] List<SeriesTypes>? seriesType = null,
        [FromQuery] HashSet<int>? seriesTags = null,
        [FromQuery] List<int>? quality = null,
        [FromQuery] CutoffSubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<ChapterResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<ChapterResource, Chapter>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "chapters.releaseDateUtc",
                "chapters.lastSearchTime",
                "series.sortTitle",
                "quality"
            },
            "chapters.releaseDateUtc",
            SortDirection.Ascending);

        if (monitored)
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Series.Monitored == true);
        }
        else
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Series.Monitored == false);
        }

        if (seriesIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => seriesIds.Contains(e.SeriesId));
        }

        if (qualityProfileIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => qualityProfileIds.Contains(e.Series.QualityProfileId));
        }

        if (seriesType?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => seriesType.Contains(e.Series.SeriesType));
        }

        var includeSeries = includeSubresources.Contains(CutoffSubresource.Series);
        var includeChapterFile = includeSubresources.Contains(CutoffSubresource.ChapterFile);
        var includeImages = includeSubresources.Contains(CutoffSubresource.Images);

        var resource = pagingSpec.ApplyToPage(spec => _chapterCutoffService.ChaptersWhereCutoffUnmet(spec, seriesTags, quality), v => MapToResource(v, includeSeries, includeChapterFile, includeImages));

        return TypedResults.Ok(resource);
    }
}
