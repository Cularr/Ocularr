using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.SignalR;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;

namespace Sonarr.Api.V5.Chapters;

[V5ApiController]
public class ChapterController : ChapterControllerWithSignalR
{
    public ChapterController(ISeriesService seriesService,
                         IChapterService chapterService,
                         IUpgradableSpecification upgradableSpecification,
                         ICustomFormatCalculationService formatCalculator,
                         IMediaFileService mediaFileService,
                         IBroadcastSignalRMessage signalRBroadcaster)
        : base(chapterService, seriesService, upgradableSpecification, formatCalculator, mediaFileService, signalRBroadcaster)
    {
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<ChapterResource>>, BadRequest> GetChapters(int? seriesId, int? volumeNumber, [FromQuery]List<int> chapterIds, int? chapterFileId, [FromQuery] ChapterSubresource[]? includeSubresources = null)
    {
        var includeSeries = includeSubresources.Contains(ChapterSubresource.Series);
        var includeChapterFile = includeSubresources.Contains(ChapterSubresource.ChapterFile);
        var includeImages = includeSubresources.Contains(ChapterSubresource.Images);

        if (seriesId.HasValue)
        {
            if (volumeNumber.HasValue)
            {
                return TypedResults.Ok(MapToResource(_chapterService.GetChaptersByVolume(seriesId.Value, volumeNumber.Value), includeSeries, includeChapterFile, includeImages));
            }

            return TypedResults.Ok(MapToResource(_chapterService.GetChapterBySeries(seriesId.Value), includeSeries, includeChapterFile, includeImages));
        }
        else if (chapterIds.Any())
        {
            return TypedResults.Ok(MapToResource(_chapterService.GetChapters(chapterIds), includeSeries, includeChapterFile, includeImages));
        }
        else if (chapterFileId.HasValue)
        {
            return TypedResults.Ok(MapToResource(_chapterService.GetChaptersByFileId(chapterFileId.Value), includeSeries, includeChapterFile, includeImages));
        }

        throw new BadRequestException("seriesId or chapterIds must be provided");
    }

    [RestPutById]
    [Consumes("application/json")]
    public Ok<ChapterResource> SetChapterMonitored([FromRoute] int id, [FromBody] ChapterResource resource)
    {
        _chapterService.SetChapterMonitored(id, resource.Monitored);

        resource = MapToResource(_chapterService.GetChapter(id), false, false, false);

        return TypedResults.Ok(resource);
    }

    [HttpPut("monitor")]
    [Consumes("application/json")]
    public Ok<List<ChapterResource>> SetChaptersMonitored([FromBody] ChaptersMonitoredResource resource, [FromQuery] ChapterSubresource[]? includeSubresources = null)
    {
        var includeImages = includeSubresources.Contains(ChapterSubresource.Images);

        if (resource.ChapterIds.Count == 1)
        {
            _chapterService.SetChapterMonitored(resource.ChapterIds.First(), resource.Monitored);
        }
        else
        {
            _chapterService.SetMonitored(resource.ChapterIds, resource.Monitored);
        }

        var resources = MapToResource(_chapterService.GetChapters(resource.ChapterIds), false, false, includeImages);

        return TypedResults.Ok(resources);
    }
}
