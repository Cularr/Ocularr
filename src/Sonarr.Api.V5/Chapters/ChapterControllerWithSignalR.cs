using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.SignalR;
using Sonarr.Api.V5.ChapterFiles;
using Sonarr.Api.V5.Series;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Chapters;

public abstract class ChapterControllerWithSignalR : RestControllerWithSignalR<ChapterResource, Chapter>,
                                                     IHandle<ChapterGrabbedEvent>,
                                                     IHandle<ChapterImportedEvent>,
                                                     IHandle<ChapterFileDeletedEvent>
{
    protected readonly IChapterService _chapterService;
    protected readonly ISeriesService _seriesService;
    protected readonly IUpgradableSpecification _upgradableSpecification;
    protected readonly ICustomFormatCalculationService _formatCalculator;
    protected readonly IMediaFileService _mediaFileService;

    protected ChapterControllerWithSignalR(IChapterService chapterService,
                                       ISeriesService seriesService,
                                       IUpgradableSpecification upgradableSpecification,
                                       ICustomFormatCalculationService formatCalculator,
                                       IMediaFileService mediaFileService,
                                       IBroadcastSignalRMessage signalRBroadcaster)
        : base(signalRBroadcaster)
    {
        _chapterService = chapterService;
        _seriesService = seriesService;
        _upgradableSpecification = upgradableSpecification;
        _formatCalculator = formatCalculator;
        _mediaFileService = mediaFileService;
    }

    protected ChapterControllerWithSignalR(IChapterService chapterService,
                                       ISeriesService seriesService,
                                       IUpgradableSpecification upgradableSpecification,
                                       ICustomFormatCalculationService formatCalculator,
                                       IMediaFileService mediaFileService,
                                       IBroadcastSignalRMessage signalRBroadcaster,
                                       string resource)
        : base(signalRBroadcaster)
    {
        _chapterService = chapterService;
        _seriesService = seriesService;
        _upgradableSpecification = upgradableSpecification;
        _formatCalculator = formatCalculator;
        _mediaFileService = mediaFileService;
    }

    protected override ChapterResource GetResourceById(int id)
    {
        var chapter = _chapterService.GetChapter(id);
        var resource = MapToResource(chapter, true, true, true);
        return resource;
    }

    protected ChapterResource MapToResource(Chapter chapter, bool includeSeries, bool includeChapterFile, bool includeImages)
    {
        var resource = chapter.ToResource();

        if (includeSeries || includeChapterFile || includeImages)
        {
            var series = chapter.Series ?? _seriesService.GetSeries(chapter.SeriesId);

            if (includeSeries)
            {
                resource.Series = series.ToResource();
            }

            if (includeChapterFile && chapter.ChapterFileId != 0)
            {
                var chapterFile = chapter.ChapterFile.Value;
                resource.ChapterFile = chapterFile.ToResource(series, _upgradableSpecification, _formatCalculator);

                if (chapterFile.IsSplitPart)
                {
                    var allSplitFiles = _mediaFileService.GetSplitFilesForChapter(chapter.Id);
                    resource.ImportedSplitParts = allSplitFiles.Count;
                    resource.ExpectedSplitTotal = chapterFile.SplitTotal;
                    resource.IsPartiallyImported = chapterFile.SplitTotal.HasValue && allSplitFiles.Count < chapterFile.SplitTotal.Value;
                }
            }

            if (includeImages)
            {
                resource.Images = chapter.Images;
            }
        }

        return resource;
    }

    protected List<ChapterResource> MapToResource(List<Chapter> chapters, bool includeSeries, bool includeChapterFile, bool includeImages)
    {
        var result = chapters.ToResource();

        if (includeSeries || includeChapterFile || includeImages)
        {
            var seriesDict = new Dictionary<int, NzbDrone.Core.Comic.Series>();
            for (var i = 0; i < chapters.Count; i++)
            {
                var chapter = chapters[i];
                var resource = result[i];

                var series = chapter.Series ?? seriesDict.GetValueOrDefault(chapters[i].SeriesId) ?? _seriesService.GetSeries(chapters[i].SeriesId);
                seriesDict[series.Id] = series;

                if (includeSeries)
                {
                    resource.Series = series.ToResource();
                }

                if (includeChapterFile && chapter.ChapterFileId != 0)
                {
                    var chapterFile = chapter.ChapterFile.Value;
                    resource.ChapterFile = chapterFile.ToResource(series, _upgradableSpecification, _formatCalculator);

                    if (chapterFile.IsSplitPart)
                    {
                        var allSplitFiles = _mediaFileService.GetSplitFilesForChapter(chapter.Id);
                        resource.ImportedSplitParts = allSplitFiles.Count;
                        resource.ExpectedSplitTotal = chapterFile.SplitTotal;
                        resource.IsPartiallyImported = chapterFile.SplitTotal.HasValue && allSplitFiles.Count < chapterFile.SplitTotal.Value;
                    }
                }

                if (includeImages)
                {
                    resource.Images = chapter.Images;
                }
            }
        }

        return result;
    }

    [NonAction]
    public void Handle(ChapterGrabbedEvent message)
    {
        foreach (var chapter in message.Chapter.Chapters)
        {
            var resource = chapter.ToResource();
            resource.Grabbed = true;

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }

    [NonAction]
    public void Handle(ChapterImportedEvent message)
    {
        foreach (var chapter in message.ChapterInfo.Chapters)
        {
            BroadcastResourceChange(ModelAction.Updated, chapter.Id);
        }
    }

    [NonAction]
    public void Handle(ChapterFileDeletedEvent message)
    {
        foreach (var chapter in message.ChapterFile.Chapters.Value)
        {
            BroadcastResourceChange(ModelAction.Updated, chapter.Id);
        }
    }
}
