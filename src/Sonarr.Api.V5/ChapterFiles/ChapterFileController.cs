using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.SignalR;
using Sonarr.Http;
using Sonarr.Http.REST;
using Sonarr.Http.REST.Attributes;
using BadRequestException = Sonarr.Http.REST.BadRequestException;

namespace Sonarr.Api.V5.ChapterFiles;

[V5ApiController]
public class ChapterFileController : RestControllerWithSignalR<ChapterFileResource, ChapterFile>,
                             IHandle<ChapterFileAddedEvent>,
                             IHandle<ChapterFileDeletedEvent>
{
    private readonly IMediaFileService _mediaFileService;
    private readonly IDeleteMediaFiles _mediaFileDeletionService;
    private readonly ISeriesService _seriesService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;

    public ChapterFileController(IBroadcastSignalRMessage signalRBroadcaster,
                         IMediaFileService mediaFileService,
                         IDeleteMediaFiles mediaFileDeletionService,
                         ISeriesService seriesService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification)
        : base(signalRBroadcaster)
    {
        _mediaFileService = mediaFileService;
        _mediaFileDeletionService = mediaFileDeletionService;
        _seriesService = seriesService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
    }

    protected override ChapterFileResource GetResourceById(int id)
    {
        var chapterFile = _mediaFileService.Get(id);
        var series = _seriesService.GetSeries(chapterFile.SeriesId);

        var resource = chapterFile.ToResource(series, _upgradableSpecification, _formatCalculator);

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<ChapterFileResource>>, BadRequest> GetChapterFiles(int? seriesId, [FromQuery] List<int>? chapterFileIds)
    {
        if (!seriesId.HasValue && chapterFileIds?.Any() == false)
        {
            throw new BadRequestException("seriesId or chapterFileIds must be provided");
        }

        if (seriesId.HasValue)
        {
            var series = _seriesService.GetSeries(seriesId.Value);
            var files = _mediaFileService.GetFilesBySeries(seriesId.Value);

            if (files == null)
            {
                return TypedResults.Ok(new List<ChapterFileResource>());
            }

            return TypedResults.Ok(files.ConvertAll(e => e.ToResource(series, _upgradableSpecification, _formatCalculator)));
        }
        else
        {
            var chapterFiles = _mediaFileService.Get(chapterFileIds);

            return TypedResults.Ok(chapterFiles.GroupBy(e => e.SeriesId)
                               .SelectMany(f => f.ToList()
                                                 .ConvertAll(e => e.ToResource(_seriesService.GetSeries(f.Key), _upgradableSpecification, _formatCalculator)))
                               .ToList());
        }
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<ChapterFileResource>, NotFound> SetQuality([FromBody] ChapterFileResource chapterFileResource)
    {
        var chapterFile = _mediaFileService.Get(chapterFileResource.Id);
        chapterFile.Quality = chapterFileResource.Quality;

        if (chapterFileResource.SceneName != null && SceneChecker.IsSceneTitle(chapterFileResource.SceneName))
        {
            chapterFile.SceneName = chapterFileResource.SceneName;
        }

        if (chapterFileResource.ReleaseGroup != null)
        {
            chapterFile.ReleaseGroup = chapterFileResource.ReleaseGroup;
        }

        _mediaFileService.Update(chapterFile);
        return TypedAccepted(chapterFile.Id);
    }

    [RestDeleteById]
    public Results<NoContent, NotFound> DeleteChapterFile(int id)
    {
        var chapterFile = _mediaFileService.Get(id);

        if (chapterFile == null)
        {
            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Chapter file not found");
        }

        var series = _seriesService.GetSeries(chapterFile.SeriesId);

        _mediaFileDeletionService.DeleteChapterFile(series, chapterFile);

        return TypedResults.NoContent();
    }

    [HttpDelete("bulk")]
    [Consumes("application/json")]
    public NoContent DeleteChapterFiles([FromBody] ChapterFileListResource resource)
    {
        var chapterFiles = _mediaFileService.GetFiles(resource.ChapterFileIds);
        var series = _seriesService.GetSeries(chapterFiles.First().SeriesId);

        foreach (var chapterFile in chapterFiles)
        {
            _mediaFileDeletionService.DeleteChapterFile(series, chapterFile);
        }

        return TypedResults.NoContent();
    }

    [HttpPut("bulk")]
    [Consumes("application/json")]
    public Ok<List<ChapterFileResource>> SetPropertiesBulk([FromBody] List<ChapterFileResource> resources)
    {
        var chapterFiles = _mediaFileService.GetFiles(resources.Select(r => r.Id));

        foreach (var chapterFile in chapterFiles)
        {
            var resourceChapterFile = resources.Single(r => r.Id == chapterFile.Id);

            if (resourceChapterFile.Languages != null)
            {
                // Don't allow user to set files with 'Original' language
                chapterFile.Languages = resourceChapterFile.Languages.Where(l => l != null && l != Language.Original).ToList();
            }

            if (resourceChapterFile.Quality != null)
            {
                chapterFile.Quality = resourceChapterFile.Quality;
            }

            if (resourceChapterFile.SceneName != null && SceneChecker.IsSceneTitle(resourceChapterFile.SceneName))
            {
                chapterFile.SceneName = resourceChapterFile.SceneName;
            }

            if (resourceChapterFile.ReleaseGroup != null)
            {
                chapterFile.ReleaseGroup = resourceChapterFile.ReleaseGroup;
            }

            if (resourceChapterFile.IndexerFlags.HasValue)
            {
                chapterFile.IndexerFlags = (IndexerFlags)resourceChapterFile.IndexerFlags;
            }

            if (resourceChapterFile.ReleaseType != null)
            {
                chapterFile.ReleaseType = (ReleaseType)resourceChapterFile.ReleaseType;
            }
        }

        _mediaFileService.Update(chapterFiles);

        var series = _seriesService.GetSeries(chapterFiles.First().SeriesId);

        return TypedResults.Ok(chapterFiles.ConvertAll(f => f.ToResource(series, _upgradableSpecification, _formatCalculator)));
    }

    [NonAction]
    public void Handle(ChapterFileAddedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.ChapterFile.Id);
    }

    [NonAction]
    public void Handle(ChapterFileDeletedEvent message)
    {
        BroadcastResourceChange(ModelAction.Deleted, message.ChapterFile.Id);
    }
}
