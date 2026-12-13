using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.SignalR;
using Ocularr.Api.V1.Series;
using Ocularr.Api.V1.WorkFiles;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Works;

public abstract class WorkControllerWithSignalR : RestControllerWithSignalR<WorkResource, Work>,
                                                     IHandle<ChapterGrabbedEvent>,
                                                     IHandle<ChapterImportedEvent>,
                                                     IHandle<WorkFileDeletedEvent>,
                                                     IHandle<WorkCoversUpdatedEvent>,
                                                     IHandle<WorkFileStatesChangedEvent>
{
    protected readonly IWorkService _workService;
    protected readonly ISeriesService _seriesService;
    protected readonly IUpgradableSpecification _upgradableSpecification;
    protected readonly ICustomFormatCalculationService _formatCalculator;
    protected readonly IMediaFileService _mediaFileService;
    private readonly IMapWorkCoversToLocal _workCoverMapper;
    private readonly IBroadcastSignalRMessage _signalRBroadcaster;

    protected WorkControllerWithSignalR(IWorkService workService,
                                       ISeriesService seriesService,
                                       IUpgradableSpecification upgradableSpecification,
                                       ICustomFormatCalculationService formatCalculator,
                                       IMediaFileService mediaFileService,
                                       IMapWorkCoversToLocal workCoverMapper,
                                       IBroadcastSignalRMessage signalRBroadcaster)
        : base(signalRBroadcaster)
    {
        _workService = workService;
        _seriesService = seriesService;
        _upgradableSpecification = upgradableSpecification;
        _formatCalculator = formatCalculator;
        _mediaFileService = mediaFileService;
        _workCoverMapper = workCoverMapper;
        _signalRBroadcaster = signalRBroadcaster;
    }

    protected WorkControllerWithSignalR(IWorkService workService,
                                       ISeriesService seriesService,
                                       IUpgradableSpecification upgradableSpecification,
                                       ICustomFormatCalculationService formatCalculator,
                                       IMediaFileService mediaFileService,
                                       IMapWorkCoversToLocal workCoverMapper,
                                       IBroadcastSignalRMessage signalRBroadcaster,
                                       string resource)
        : base(signalRBroadcaster)
    {
        _workService = workService;
        _seriesService = seriesService;
        _upgradableSpecification = upgradableSpecification;
        _formatCalculator = formatCalculator;
        _mediaFileService = mediaFileService;
        _workCoverMapper = workCoverMapper;
        _signalRBroadcaster = signalRBroadcaster;
    }

    protected override WorkResource GetResourceById(int id)
    {
        var chapter = _workService.GetWork(id);
        var resource = MapToResource(chapter, true, true, true);
        return resource;
    }

    private NzbDrone.Core.Comic.Series FileSeries(WorkFile file, NzbDrone.Core.Comic.Series series, Dictionary<int, NzbDrone.Core.Comic.Series> seriesDict)
    {
        if (file.SeriesId == series.Id)
        {
            return series;
        }

        if (!seriesDict.TryGetValue(file.SeriesId, out var owner))
        {
            owner = _seriesService.GetSeries(file.SeriesId);
            seriesDict[owner.Id] = owner;
        }

        return owner;
    }

    protected WorkResource MapToResource(Work work, bool includeSeries, bool includeWorkFile, bool includeImages)
    {
        return MapToResource(new List<Work> { work }, includeSeries, includeWorkFile, includeImages).Single();
    }

    protected List<WorkResource> MapToResource(List<Work> works, bool includeSeries, bool includeWorkFile, bool includeImages)
    {
        var result = works.ToResource();
        var seriesDict = new Dictionary<int, NzbDrone.Core.Comic.Series>();
        var seriesWorksDict = new Dictionary<int, SeriesWorks>();
        var links = _workService.GetWorkLinks(works.Select(w => w.Id).Distinct()).ToLookup(l => l.WorkId, l => l.SeriesId);
        var linkedSeries = links.Any(g => g.Skip(1).Any())
            ? _seriesService.GetSeries(links.SelectMany(g => g).Distinct()).ToDictionary(s => s.Id)
            : new Dictionary<int, NzbDrone.Core.Comic.Series>();
        var filesByWork = _mediaFileService.GetFilesGroupedByWork(works.Where(w => w.FileState is WorkFileState.Direct or WorkFileState.Partial).Select(w => w.Id).Distinct().ToList());

        for (var i = 0; i < works.Count; i++)
        {
            var work = works[i];
            var resource = result[i];

            if (!seriesWorksDict.TryGetValue(work.SeriesId, out var seriesWorks))
            {
                seriesWorks = _workService.GetSeriesWorks(work.SeriesId);
                seriesWorksDict[work.SeriesId] = seriesWorks;
            }

            resource.ParentWorkIds = seriesWorks.GetParents(work).Select(w => w.Id).ToList();
            resource.LinkedSeries = links[work.Id]
                .Where(id => id != work.SeriesId && linkedSeries.ContainsKey(id))
                .Select(id => new LinkedSeriesResource { SeriesId = id, Title = linkedSeries[id].Title, TitleSlug = linkedSeries[id].TitleSlug })
                .ToList();

            var allFiles = work.FileState is WorkFileState.Direct or WorkFileState.Partial ? filesByWork[work.Id].ToList() : new List<WorkFile>();
            var ownFiles = allFiles.Where(f => f.SeriesId == work.SeriesId).ToList();
            var workFiles = ownFiles.Any() ? ownFiles : allFiles;
            resource.WorkFileIds = workFiles.Select(f => f.Id).ToList();

            if (!includeSeries && !includeWorkFile && !includeImages)
            {
                continue;
            }

            var series = work.Series ?? seriesDict.GetValueOrDefault(work.SeriesId) ?? _seriesService.GetSeries(work.SeriesId);
            seriesDict[series.Id] = series;

            if (includeSeries)
            {
                resource.Series = series.ToResource();
            }

            if (includeWorkFile)
            {
                resource.WorkFiles = workFiles.Select(f => f.ToResource(FileSeries(f, series, seriesDict), _upgradableSpecification, _formatCalculator)).ToList();

                var chapterPartFile = workFiles.FirstOrDefault(f => f.IsChapterPart);

                if (chapterPartFile != null)
                {
                    resource.ImportedChapterParts = workFiles.Count(f => f.IsChapterPart);
                    resource.ExpectedChapterPartTotal = chapterPartFile.ChapterPartTotal;
                    resource.IsPartiallyImported = work.FileState == WorkFileState.Partial;
                }
            }

            if (includeImages)
            {
                resource.Images = _workCoverMapper.ConvertToLocalUrls(work, seriesWorks);
            }
        }

        return result;
    }

    [NonAction]
    public void Handle(ChapterGrabbedEvent message)
    {
        foreach (var resource in MapToResource(message.Chapter.Works, false, false, true))
        {
            resource.Grabbed = true;

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }

    [NonAction]
    public void Handle(ChapterImportedEvent message)
    {
        BroadcastWorks(message.ChapterInfo.Works);
    }

    [NonAction]
    public void Handle(WorkFileDeletedEvent message)
    {
        BroadcastWorks(message.WorkFile.Works.Value.Where(w => w.SeriesId > 0));
    }

    [NonAction]
    public void Handle(WorkFileStatesChangedEvent message)
    {
        BroadcastWorks(message.Works);
    }

    [NonAction]
    public void Handle(WorkCoversUpdatedEvent message)
    {
        BroadcastWorks(_workService.GetWorkLinks(message.Works.Select(w => w.Id)).Select(l => new Work { Id = l.WorkId, SeriesId = l.SeriesId }));
    }

    private void BroadcastWorks(IEnumerable<Work> works)
    {
        if (!_signalRBroadcaster.IsConnected)
        {
            return;
        }

        var current = works.GroupBy(w => w.SeriesId)
                           .SelectMany(g => _workService.GetWorks(g.Key, g.Select(w => w.Id)))
                           .ToList();
        var owners = _workService.GetWorks(current.Select(w => w.Id).Distinct())
                                 .Where(o => !current.Any(w => w.Id == o.Id && w.SeriesId == o.SeriesId));

        foreach (var resource in MapToResource(current.Concat(owners).ToList(), true, true, true))
        {
            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }
}
