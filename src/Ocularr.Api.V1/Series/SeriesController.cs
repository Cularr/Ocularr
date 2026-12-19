using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.SignalR;
using Ocularr.Http;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.Series;

[V1ApiController]
public class SeriesController : RestControllerWithSignalR<SeriesResource, NzbDrone.Core.Comic.Series>,
                            IHandle<ChapterImportedEvent>,
                            IHandle<WorkFileDeletedEvent>,
                            IHandle<SeriesUpdatedEvent>,
                            IHandle<SeriesEditedEvent>,
                            IHandle<SeriesDeletedEvent>,
                            IHandle<SeriesRenamedEvent>,
                            IHandle<SeriesBulkEditedEvent>,
                            IHandle<MediaCoversUpdatedEvent>,
                            IHandle<SeriesWorksMonitoredChangedEvent>,
                            IHandle<WorkFileStatesChangedEvent>
{
    private readonly ISeriesService _seriesService;
    private readonly IAddSeriesService _addSeriesService;
    private readonly ISeriesStatisticsService _seriesStatisticsService;
    private readonly IAlternativeTitleService _alternativeTitleService;
    private readonly ISeriesTranslationService _seriesTranslationService;
    private readonly ISeriesExternalLinkService _seriesExternalLinkService;
    private readonly IMapCoversToLocal _coverMapper;
    private readonly IRootFolderService _rootFolderService;
    private readonly IWorkService _workService;
    private readonly IApplyEditionProfileService _applyEditionProfileService;

    private readonly LockByIdPool _seriesLockPool = new();

    public SeriesController(IBroadcastSignalRMessage signalRBroadcaster,
                        ISeriesService seriesService,
                        IAddSeriesService addSeriesService,
                        ISeriesStatisticsService seriesStatisticsService,
                        IAlternativeTitleService alternativeTitleService,
                        ISeriesTranslationService seriesTranslationService,
                        ISeriesExternalLinkService seriesExternalLinkService,
                        IMapCoversToLocal coverMapper,
                        IRootFolderService rootFolderService,
                        IWorkService workService,
                        IApplyEditionProfileService applyEditionProfileService,
                        RootFolderValidator rootFolderValidator,
                        MappedNetworkDriveValidator mappedNetworkDriveValidator,
                        SeriesPathValidator seriesPathValidator,
                        SeriesExistsValidator seriesExistsValidator,
                        SeriesAncestorValidator seriesAncestorValidator,
                        SystemFolderValidator systemFolderValidator,
                        QualityProfileExistsValidator qualityProfileExistsValidator,
                        EditionProfileExistsValidator editionProfileExistsValidator,
                        RootFolderExistsValidator rootFolderExistsValidator,
                        SeriesFolderAsRootFolderValidator seriesFolderAsRootFolderValidator,
                        ReservedFolderValidator reservedFolderValidator)
        : base(signalRBroadcaster)
    {
        _seriesService = seriesService;
        _addSeriesService = addSeriesService;
        _seriesStatisticsService = seriesStatisticsService;
        _alternativeTitleService = alternativeTitleService;
        _seriesTranslationService = seriesTranslationService;
        _seriesExternalLinkService = seriesExternalLinkService;

        _coverMapper = coverMapper;
        _rootFolderService = rootFolderService;
        _workService = workService;
        _applyEditionProfileService = applyEditionProfileService;

        SharedValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .IsValidPath()
            .SetValidator(rootFolderValidator)
            .SetValidator(mappedNetworkDriveValidator)
            .SetValidator(seriesPathValidator)
            .SetValidator(seriesAncestorValidator)
            .SetValidator(systemFolderValidator)
            .SetValidator(reservedFolderValidator)
            .When(s => s.Path.IsNotNullOrWhiteSpace());

        PostValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath()
            .When(s => s.RootFolderPath.IsNullOrWhiteSpace());
        PostValidator.RuleFor(s => s.RootFolderPath).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath()
            .SetValidator(rootFolderExistsValidator)
            .SetValidator(seriesFolderAsRootFolderValidator)
            .When(s => s.Path.IsNullOrWhiteSpace());

        PutValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath();

        SharedValidator.RuleFor(s => s.QualityProfileId).Cascade(CascadeMode.Stop)
            .ValidId()
            .SetValidator(qualityProfileExistsValidator);

        SharedValidator.RuleFor(s => s.EditionProfileId).SetValidator(editionProfileExistsValidator);

        SharedValidator.RuleFor(s => s.Language).Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(l => IsoLanguages.Get(l!) != null)
            .WithMessage("Invalid Language value");

        PostValidator.RuleFor(s => s.EditionProfileId).ValidId();
        PostValidator.RuleFor(s => s.Title).NotEmpty();
        PostValidator.RuleFor(s => s.ForeignSeriesId).NotEmpty().SetValidator(seriesExistsValidator);
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<SeriesResource>> AllSeries(Guid? foreignSeriesId, [FromQuery] SeriesSubresource[]? includeSubresources = null)
    {
        var seriesStats = _seriesStatisticsService.SeriesStatistics();
        var seriesResources = new List<SeriesResource>();
        var includeVolumeImages = includeSubresources.Contains(SeriesSubresource.VolumeImages);

        if (foreignSeriesId.HasValue)
        {
            seriesResources.AddIfNotNull(_seriesService.FindByForeignSeriesId(foreignSeriesId.Value)?.ToResource(includeVolumeImages));
        }
        else
        {
            seriesResources.AddRange(_seriesService.GetAllSeries().Select(s => s.ToResource(includeVolumeImages)));
        }

        PopulateVolumes(seriesResources, includeVolumeImages);
        MapCoversToLocal(seriesResources.ToArray());
        LinkSeriesStatistics(seriesResources, seriesStats.ToDictionary(x => x.SeriesId));
        PopulateAlternateTitles(seriesResources);
        PopulateTranslations(seriesResources);
        seriesResources.ForEach(r => r.PopulateExternalLinks(_seriesExternalLinkService));
        seriesResources.ForEach(LinkRootFolderPath);

        return TypedResults.Ok(seriesResources);
    }

    [NonAction]
    public override Results<Ok<SeriesResource>, NotFound> GetResourceByIdWithErrorHandler(int id)
    {
        return base.GetResourceByIdWithErrorHandler(id);
    }

    [RestGetById]
    [Produces("application/json")]
    public Results<Ok<SeriesResource>, NotFound> GetResourceByIdWithErrorHandler(int id, [FromQuery] SeriesSubresource[]? includeSubresources = null)
    {
        var includeVolumeImages = includeSubresources.Contains(SeriesSubresource.VolumeImages);

        try
        {
            var series = GetSeriesResourceById(id, includeVolumeImages);

            return series == null ? TypedResults.NotFound() : TypedResults.Ok(series);
        }
        catch (ModelNotFoundException)
        {
            return TypedResults.NotFound();
        }
    }

    protected override SeriesResource? GetResourceById(int id)
    {
        var includeSubresources = Request?.Query["includeSubresources"].Select(v =>
        {
            if (Enum.TryParse<SeriesSubresource>(v, true, out var enumValue))
            {
                return enumValue;
            }

            throw new BadRequestException($"The value '{v}' is not valid.");
        }) ?? [];

        var includeVolumeImages = includeSubresources.Contains(SeriesSubresource.VolumeImages);

        return GetSeriesResourceById(id, includeVolumeImages);
    }

    private SeriesResource? GetSeriesResourceById(int id, bool includeVolumeImages)
    {
        var series = _seriesService.GetSeries(id);

        return GetSeriesResource(series, includeVolumeImages);
    }

    [RestPostById]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Created<SeriesResource>, NotFound> AddSeries([FromBody] SeriesResource seriesResource)
    {
        var series = _addSeriesService.AddSeries(seriesResource.ToModel());

        return TypedCreated(series.Id);
    }

    [RestPutById]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Accepted<SeriesResource>, NotFound> UpdateSeries([FromBody] SeriesResource seriesResource, [FromQuery] bool moveFiles = false)
    {
        var series = _seriesService.GetSeries(seriesResource.Id);
        var sourcePath = series.Path;
        var destinationPath = seriesResource.Path;
        var editionChanged = seriesResource.SelectedCollectionId != series.SelectedCollectionId;
        var editionProfileChanged = seriesResource.EditionProfileId != series.EditionProfileId;

        var model = seriesResource.ToModel(series);

        if (editionChanged)
        {
            _applyEditionProfileService.SelectManualIfEditionNotInProfile(model);
        }
        else if (editionProfileChanged)
        {
            _applyEditionProfileService.SelectEdition(model);
        }

        _seriesService.UpdateSeries(model, sourcePath, destinationPath, moveFiles);

        if (editionChanged)
        {
            _applyEditionProfileService.SwitchToManualIfEditionsDiffer(model);
        }
        else if (editionProfileChanged)
        {
            _applyEditionProfileService.Apply(model);
        }

        return TypedAccepted(seriesResource.Id);
    }

    [HttpPut("{id:int}/volume")]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Ok<VolumeResource>, NotFound> UpdateVolumeMonitored([FromRoute] int id, [FromBody] VolumeResource volumeResource)
    {
        lock (_seriesLockPool.GetLock(id))
        {
            var series = _seriesService.GetSeries(id);
            var volume = _workService.GetWorksBySeries(id).FirstOrDefault(w => w.Kind == WorkKind.Volume && w.Id == volumeResource.WorkId);

            if (volume == null)
            {
                return TypedResults.NotFound();
            }

            _workService.SetWorkMonitored(volume.Id, volumeResource.Monitored, id);
            volume.Monitored = volumeResource.Monitored;

            BroadcastResourceChange(ModelAction.Updated, GetSeriesResource(series, false)!);

            return TypedResults.Ok(volume.ToResource());
        }
    }

    [RestDeleteById]
    public NoContent DeleteSeries(int id, bool deleteFiles = false, bool addImportListExclusion = false)
    {
        _seriesService.DeleteSeries(new List<int> { id }, deleteFiles, addImportListExclusion);

        return TypedResults.NoContent();
    }

    private SeriesResource? GetSeriesResource(NzbDrone.Core.Comic.Series? series, bool includeVolumeImages)
    {
        if (series == null)
        {
            return null;
        }

        var resource = series.ToResource(includeVolumeImages);
        PopulateVolumes(new List<SeriesResource> { resource }, includeVolumeImages);
        MapCoversToLocal(resource);
        FetchAndLinkSeriesStatistics(resource);
        PopulateAlternateTitles(resource);
        PopulateTranslations(resource);
        resource.PopulateExternalLinks(_seriesExternalLinkService);
        LinkRootFolderPath(resource);

        return resource;
    }

    private void MapCoversToLocal(params SeriesResource[] series)
    {
        foreach (var seriesResource in series)
        {
            _coverMapper.ConvertToLocalUrls(seriesResource.Id, seriesResource.Images, seriesResource.Added);
        }
    }

    private void FetchAndLinkSeriesStatistics(SeriesResource resource)
    {
        LinkSeriesStatistics(resource, _seriesStatisticsService.SeriesStatistics(resource.Id, resource.QualityProfileId));
    }

    private void LinkSeriesStatistics(List<SeriesResource> resources, Dictionary<int, SeriesStatistics> seriesStatistics)
    {
        foreach (var series in resources)
        {
            if (seriesStatistics.TryGetValue(series.Id, out var stats))
            {
                LinkSeriesStatistics(series, stats);
            }
        }
    }

    private void LinkSeriesStatistics(SeriesResource resource, SeriesStatistics seriesStatistics)
    {
        // Only set last released from statistics if it's missing from the series itself
        resource.LastReleased ??= seriesStatistics.LastReleased;

        resource.PreviousReleasing = seriesStatistics.PreviousReleasing;
        resource.NextReleasing = seriesStatistics.NextReleasing;
        resource.Statistics = seriesStatistics.ToResource(resource.Volumes);

        if (seriesStatistics.VolumeStatistics != null)
        {
            foreach (var volume in resource.Volumes)
            {
                volume.Statistics = seriesStatistics.VolumeStatistics?.SingleOrDefault(s => s.WorkId == volume.WorkId)?.ToResource();
            }
        }
    }

    private void PopulateVolumes(List<SeriesResource> resources, bool includeImages)
    {
        var volumes = _workService.GetWorksBySeries(resources.Select(r => r.Id).ToList())
            .ToLookup(w => w.SeriesId);

        var seriesIds = resources.Select(r => r.Id).ToList();
        var collections = _workService.GetCollections(seriesIds).ToLookup(c => c.SeriesId);
        var members = _workService.GetCollectionMembers(seriesIds).ToLookup(m => m.SeriesId);

        foreach (var resource in resources)
        {
            resource.Volumes = volumes[resource.Id].OrderBy(w => w.Number).ToEditionVolumeResource(includeImages);
            resource.Collections = collections[resource.Id].Select(c => c.ToResource(members[resource.Id])).ToList();
        }
    }

    private void PopulateTranslations(List<SeriesResource> resources)
    {
        resources.PopulateTranslations(_seriesTranslationService.GetTranslations());
    }

    private void PopulateTranslations(SeriesResource resource)
    {
        resource.Translations = _seriesTranslationService.GetTranslations(resource.Id).ToResource();
    }

    private void PopulateAlternateTitles(List<SeriesResource> resources)
    {
        foreach (var resource in resources)
        {
            PopulateAlternateTitles(resource);
        }
    }

    private void PopulateAlternateTitles(SeriesResource resource)
    {
        var cleanTitle = resource.Title.CleanSeriesTitle();

        resource.AlternateTitles = _alternativeTitleService.GetAllTitlesForSeries(resource.Id).Where(t => t.CleanTitle != cleanTitle).Select(AlternateTitleResourceMapper.ToResource).ToList();
    }

    private void LinkRootFolderPath(SeriesResource resource)
    {
        resource.RootFolderPath = _rootFolderService.GetBestRootFolderPath(resource.Path);
    }

    [NonAction]
    public void Handle(ChapterImportedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.ImportedChapter.SeriesId);
    }

    [NonAction]
    public void Handle(WorkFileDeletedEvent message)
    {
        if (message.Reason == DeleteMediaFileReason.Upgrade)
        {
            return;
        }

        BroadcastResourceChange(ModelAction.Updated, message.WorkFile.SeriesId);
    }

    [NonAction]
    public void Handle(SeriesUpdatedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.Series.Id);
    }

    [NonAction]
    public void Handle(SeriesEditedEvent message)
    {
        var resource = GetSeriesResource(message.Series, false);

        if (resource == null)
        {
            return;
        }

        resource.WorksChanged = message.ChaptersChanged;
        BroadcastResourceChange(ModelAction.Updated, resource);
    }

    [NonAction]
    public void Handle(SeriesDeletedEvent message)
    {
        foreach (var series in message.Series)
        {
            var resource = GetSeriesResource(series, false);

            if (resource == null)
            {
                continue;
            }

            BroadcastResourceChange(ModelAction.Deleted, resource);
        }
    }

    [NonAction]
    public void Handle(SeriesRenamedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.Series.Id);
    }

    [NonAction]
    public void Handle(SeriesBulkEditedEvent message)
    {
        foreach (var series in message.Series)
        {
            var resource = GetSeriesResource(series, false);

            if (resource == null)
            {
                continue;
            }

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }

    [NonAction]
    public void Handle(MediaCoversUpdatedEvent message)
    {
        if (message.Updated)
        {
            BroadcastResourceChange(ModelAction.Updated, message.Series.Id);
        }
    }

    [NonAction]
    public void Handle(SeriesWorksMonitoredChangedEvent message)
    {
        foreach (var seriesId in message.SeriesIds)
        {
            BroadcastResourceChange(ModelAction.Updated, seriesId);
        }
    }

    [NonAction]
    public void Handle(WorkFileStatesChangedEvent message)
    {
        foreach (var seriesId in message.SeriesIds)
        {
            BroadcastResourceChange(ModelAction.Updated, seriesId);
        }
    }
}
