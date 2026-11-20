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
using Ocularr.Http;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;
using BadRequestException = Ocularr.Http.REST.BadRequestException;

namespace Ocularr.Api.V1.WorkFiles;

[V1ApiController]
public class WorkFileController : RestControllerWithSignalR<WorkFileResource, WorkFile>,
                             IHandle<WorkFileAddedEvent>,
                             IHandle<WorkFileDeletedEvent>,
                             IHandle<WorkFileRetaggedEvent>
{
    private readonly IMediaFileService _mediaFileService;
    private readonly IDeleteSharedWorkFiles _sharedWorkFileDeletionService;
    private readonly ISeriesService _seriesService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;

    public WorkFileController(IBroadcastSignalRMessage signalRBroadcaster,
                         IMediaFileService mediaFileService,
                         IDeleteSharedWorkFiles sharedWorkFileDeletionService,
                         ISeriesService seriesService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification)
        : base(signalRBroadcaster)
    {
        _mediaFileService = mediaFileService;
        _sharedWorkFileDeletionService = sharedWorkFileDeletionService;
        _seriesService = seriesService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
    }

    protected override WorkFileResource GetResourceById(int id)
    {
        var workFile = _mediaFileService.Get(id);
        var series = _seriesService.GetSeries(workFile.SeriesId);

        var resource = workFile.ToResource(series, _upgradableSpecification, _formatCalculator);

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<WorkFileResource>>, BadRequest> GetWorkFiles(int? seriesId, [FromQuery] List<int>? workFileIds)
    {
        if (!seriesId.HasValue && workFileIds?.Any() == false)
        {
            throw new BadRequestException("seriesId or workFileIds must be provided");
        }

        if (seriesId.HasValue)
        {
            var series = _seriesService.GetSeries(seriesId.Value);
            var files = _mediaFileService.GetFilesBySeries(seriesId.Value);

            if (files == null)
            {
                return TypedResults.Ok(new List<WorkFileResource>());
            }

            return TypedResults.Ok(files.ConvertAll(e => e.ToResource(series, _upgradableSpecification, _formatCalculator)));
        }
        else
        {
            var workFiles = _mediaFileService.Get(workFileIds);

            return TypedResults.Ok(workFiles.GroupBy(e => e.SeriesId)
                               .SelectMany(f => f.ToList()
                                                 .ConvertAll(e => e.ToResource(_seriesService.GetSeries(f.Key), _upgradableSpecification, _formatCalculator)))
                               .ToList());
        }
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<WorkFileResource>, NotFound> SetQuality([FromBody] WorkFileResource workFileResource)
    {
        var workFile = _mediaFileService.Get(workFileResource.Id);
        workFile.Quality = workFileResource.Quality;

        if (workFileResource.SceneName != null && SceneChecker.IsSceneTitle(workFileResource.SceneName))
        {
            workFile.SceneName = workFileResource.SceneName;
        }

        if (workFileResource.ReleaseGroup != null)
        {
            workFile.ReleaseGroup = workFileResource.ReleaseGroup;
        }

        _mediaFileService.Update(workFile);
        return TypedAccepted(workFile.Id);
    }

    [RestDeleteById]
    public Results<NoContent, NotFound> DeleteWorkFile(int id, bool deleteLinked = false)
    {
        var workFile = _mediaFileService.Get(id);

        if (workFile == null)
        {
            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Work file not found");
        }

        var series = _seriesService.GetSeries(workFile.SeriesId);

        _sharedWorkFileDeletionService.Delete(series, workFile, deleteLinked);

        return TypedResults.NoContent();
    }

    [HttpDelete("bulk")]
    [Consumes("application/json")]
    public NoContent DeleteWorkFiles([FromBody] WorkFileListResource resource, bool deleteLinked = false)
    {
        var workFiles = _mediaFileService.GetFiles(resource.WorkFileIds);
        var seriesIds = workFiles.Select(f => f.SeriesId).ToHashSet();
        var groups = workFiles.GroupBy(f => f.SeriesId)
                              .Select(g => new SeriesFileGroup(_seriesService.GetSeries(g.Key), g.ToList()))
                              .ToList();

        if (groups.Any())
        {
            _sharedWorkFileDeletionService.Delete(groups, deleteLinked, seriesIds);
        }

        return TypedResults.NoContent();
    }

    [HttpPut("bulk")]
    [Consumes("application/json")]
    public Ok<List<WorkFileResource>> SetPropertiesBulk([FromBody] List<WorkFileResource> resources)
    {
        var workFiles = _mediaFileService.GetFiles(resources.Select(r => r.Id));

        foreach (var workFile in workFiles)
        {
            var resourceWorkFile = resources.Single(r => r.Id == workFile.Id);

            if (resourceWorkFile.Languages != null)
            {
                // Don't allow user to set files with 'Original' language
                workFile.Languages = resourceWorkFile.Languages.Where(l => l != null && l != Language.Original).ToList();
            }

            if (resourceWorkFile.Quality != null)
            {
                workFile.Quality = resourceWorkFile.Quality;
            }

            if (resourceWorkFile.SceneName != null && SceneChecker.IsSceneTitle(resourceWorkFile.SceneName))
            {
                workFile.SceneName = resourceWorkFile.SceneName;
            }

            if (resourceWorkFile.ReleaseGroup != null)
            {
                workFile.ReleaseGroup = resourceWorkFile.ReleaseGroup;
            }

            if (resourceWorkFile.IndexerFlags.HasValue)
            {
                workFile.IndexerFlags = (IndexerFlags)resourceWorkFile.IndexerFlags;
            }

            if (resourceWorkFile.ReleaseType != null)
            {
                workFile.ReleaseType = (ReleaseType)resourceWorkFile.ReleaseType;
            }
        }

        _mediaFileService.Update(workFiles);

        var series = _seriesService.GetSeries(workFiles.First().SeriesId);

        return TypedResults.Ok(workFiles.ConvertAll(f => f.ToResource(series, _upgradableSpecification, _formatCalculator)));
    }

    [NonAction]
    public void Handle(WorkFileAddedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.WorkFile.Id);
    }

    [NonAction]
    public void Handle(WorkFileDeletedEvent message)
    {
        BroadcastResourceChange(ModelAction.Deleted, message.WorkFile.Id);
    }

    [NonAction]
    public void Handle(WorkFileRetaggedEvent message)
    {
        if (message.WorkFile.Id > 0)
        {
            BroadcastResourceChange(ModelAction.Updated, message.WorkFile.Id);
        }
    }
}
