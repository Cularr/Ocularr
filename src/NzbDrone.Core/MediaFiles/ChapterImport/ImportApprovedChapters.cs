using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Extras;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IImportApprovedChapters
    {
        List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto);
    }

    public class ImportApprovedChapters : IImportApprovedChapters
    {
        private readonly IUpgradeMediaFiles _workFileUpgrader;
        private readonly IMediaFileService _mediaFileService;
        private readonly IExtraService _extraService;
        private readonly IExistingExtraFiles _existingExtraFiles;
        private readonly IDiskProvider _diskProvider;
        private readonly IHistoryService _historyService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IChapterPartGroupingService _chapterPartGroupingService;
        private readonly IComicTagService _comicTagService;
        private readonly IWorkFileStateService _fileStateService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public ImportApprovedChapters(IUpgradeMediaFiles workFileUpgrader,
                                      IMediaFileService mediaFileService,
                                      IExtraService extraService,
                                      IExistingExtraFiles existingExtraFiles,
                                      IDiskProvider diskProvider,
                                      IHistoryService historyService,
                                      IEventAggregator eventAggregator,
                                      IManageCommandQueue commandQueueManager,
                                      IChapterPartGroupingService chapterPartGroupingService,
                                      IComicTagService comicTagService,
                                      IWorkFileStateService fileStateService,
                                      IWorkService workService,
                                      Logger logger)
        {
            _workFileUpgrader = workFileUpgrader;
            _mediaFileService = mediaFileService;
            _extraService = extraService;
            _existingExtraFiles = existingExtraFiles;
            _diskProvider = diskProvider;
            _historyService = historyService;
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
            _chapterPartGroupingService = chapterPartGroupingService;
            _comicTagService = comicTagService;
            _fileStateService = fileStateService;
            _workService = workService;
            _logger = logger;
        }

        public List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto)
        {
            using var deferredFileStates = newDownload ? null : _fileStateService.DeferRecalculation();

            var qualifiedImports = decisions
                .Where(decision => decision.Approved)
                .GroupBy(decision => decision.LocalWork.Series.Id)
                .SelectMany(group => group
                    .OrderByDescending(decision => decision.LocalWork.Quality, new QualityModelComparer(group.First().LocalWork.Series.QualityProfile))
                    .ThenByDescending(decision => decision.LocalWork.Size))
                .ToList();

            var importResults = new List<ImportResult>();

            var chapterPartLocalWorks = qualifiedImports.Select(d => d.LocalWork).ToList();
            var chapterPartGroups = _chapterPartGroupingService.GroupChapterParts(chapterPartLocalWorks);
            var rejectedByGrouping = new Dictionary<string, string>();

            var validGroups = new List<ChapterPartGroup>();

            foreach (var group in chapterPartGroups)
            {
                var existingFiles = group.Parts.First().Works
                                         .SelectMany(w => _mediaFileService.GetFilesByWork(w.Id).Where(f => f.SeriesId == w.SeriesId))
                                         .Where(f => f.IsChapterPart && f.ChapterPart.HasValue)
                                         .ToList();

                var replacesParts = group.Parts.Any(p => p.ChapterPartInfo?.ChapterPart is { } part && existingFiles.Any(f => f.ChapterPart == part));
                var existingParts = existingFiles.Where(f => group.ExpectedTotal == null || f.ChapterPartTotal == group.ExpectedTotal)
                                                 .Select(f => f.ChapterPart.Value)
                                                 .ToHashSet();

                group.Parts.ForEach(p => p.CompleteChapterPartSetTotal = group.IsComplete ? group.ExpectedTotal ?? group.Parts.Count : null);

                if (!newDownload && group.Parts.All(p => p.ExistingFile))
                {
                    continue;
                }

                var rejection = replacesParts && !group.IsComplete
                    ? "Chapter parts are only replaced as a complete set"
                    : _chapterPartGroupingService.ValidateChapterPartGroup(group, replacesParts ? null : existingParts)
                        ? null
                        : "Chapter part can't be trusted without its other parts";

                if (rejection == null)
                {
                    validGroups.Add(group);
                    continue;
                }

                foreach (var part in group.Parts)
                {
                    rejectedByGrouping[part.Path] = rejection;
                }
            }

            foreach (var group in validGroups)
            {
                var preferred = validGroups.Where(g => g.Parts.First().Works.Select(w => w.Id).Intersect(group.Parts.First().Works.Select(w => w.Id)).Any())
                                           .OrderByDescending(g => g.IsComplete)
                                           .ThenByDescending(g => g.Parts.Count)
                                           .First();

                if (preferred != group)
                {
                    group.Parts.ForEach(p => rejectedByGrouping[p.Path] = "Chapter parts come from another release");
                }
            }

            var groupingResults = qualifiedImports.Where(d => rejectedByGrouping.ContainsKey(d.LocalWork.Path))
                                                  .Select(d => new ImportResult(d, rejectedByGrouping[d.LocalWork.Path]))
                                                  .ToList();

            qualifiedImports = qualifiedImports.Where(d => !rejectedByGrouping.ContainsKey(d.LocalWork.Path)).ToList();

            foreach (var importDecision in qualifiedImports.OrderBy(e => e.LocalWork.Works.Select(chapter => chapter.Number ?? 0).DefaultIfEmpty().Min())
                                                           .ThenByDescending(e => e.LocalWork.Size)
                                                           .ThenBy(e => e.LocalWork.FileChapterInfo?.ChapterPart ?? e.LocalWork.FolderChapterInfo?.ChapterPart ?? 0))
            {
                var localWork = importDecision.LocalWork;
                var oldFiles = new List<DeletedWorkFile>();

                try
                {
                    // check if already imported
                    if (importResults.Where(r => localWork.ChapterPartInfo?.IsOtherChapterPart(r.ImportDecision.LocalWork.ChapterPartInfo) != true)
                                     .SelectMany(r => r.ImportDecision.LocalWork.Works)
                                     .Select(e => e.Id)
                                     .Intersect(localWork.Works.Select(e => e.Id))
                                     .Any() || CoversOtherVolumeOfBatch(localWork, importResults))
                    {
                        importResults.Add(new ImportResult(importDecision, "Chapter has already been imported"));
                        continue;
                    }

                    var workFile = localWork.ToWorkFile();
                    workFile.Size = _diskProvider.GetMediaSize(localWork.Path);

                    var chapterPartInfo = localWork.ChapterPartInfo;
                    workFile.IsChapterPart = chapterPartInfo?.IsChapterPart ?? false;
                    workFile.ChapterPart = chapterPartInfo?.ChapterPart;
                    workFile.ChapterPartTotal = chapterPartInfo?.ChapterPartTotal;

                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var grabHistory = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                            .OrderByDescending(h => h.Date)
                            .FirstOrDefault(h => h.EventType == WorkHistoryEventType.Grabbed);

                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            workFile.IndexerFlags = flags;
                        }

                        // Prefer the release type from the grabbed history
                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("releaseType"), true, out ReleaseType releaseType) &&
                            releaseType != ReleaseType.Unknown)
                        {
                            workFile.ReleaseType = releaseType;
                        }
                    }

                    bool copyOnly;
                    switch (importMode)
                    {
                        default:
                        case ImportMode.Auto:
                            copyOnly = downloadClientItem is { CanMoveFiles: false };
                            break;
                        case ImportMode.Move:
                            copyOnly = false;
                            break;
                        case ImportMode.Copy:
                            copyOnly = true;
                            break;
                    }

                    if (newDownload)
                    {
                        if (downloadClientItem is { OutputPath.IsEmpty: false })
                        {
                            var outputDirectory = downloadClientItem.OutputPath.Directory.ToString();

                            if (outputDirectory.IsParentPath(localWork.Path))
                            {
                                workFile.OriginalFilePath = outputDirectory.GetRelativePath(localWork.Path);
                            }
                        }

                        oldFiles = _workFileUpgrader.UpgradeWorkFile(workFile, localWork, copyOnly).OldFiles;
                    }
                    else
                    {
                        // Delete existing files from the DB mapped to this path
                        var previousFiles = _mediaFileService.GetFilesWithRelativePath(localWork.Series.Id, workFile.RelativePath);

                        foreach (var previousFile in previousFiles)
                        {
                            _mediaFileService.Delete(previousFile, DeleteMediaFileReason.ManualOverride);
                        }

                        try
                        {
                            _comicTagService.WriteTags(workFile, false);
                        }
                        catch (Exception ex)
                        {
                            _logger.Warn(ex, "Failed to write tags for {0}", workFile.Path);
                        }
                    }

                    workFile = _mediaFileService.Add(workFile);
                    importResults.Add(new ImportResult(importDecision, workFile));

                    if (newDownload)
                    {
                        if (localWork.ScriptImported)
                        {
                            _existingExtraFiles.ImportExtraFiles(localWork.Series, localWork.PossibleExtraFiles, localWork.FileNameBeforeRename);

                            if (localWork.FileNameBeforeRename != workFile.RelativePath)
                            {
                                _extraService.MoveFilesAfterRename(localWork.Series, workFile);
                            }
                        }

                        if (!localWork.ScriptImported || localWork.ShouldImportExtras)
                        {
                            _extraService.ImportChapter(localWork, workFile, copyOnly);
                        }
                    }

                    _eventAggregator.PublishEvent(new ChapterImportedEvent(localWork, workFile, oldFiles, newDownload, downloadClientItem));
                }
                catch (RootFolderNotFoundException e)
                {
                    _logger.Warn(e, "Couldn't import chapter " + localWork);
                    _eventAggregator.PublishEvent(new ChapterImportFailedEvent(e, localWork, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import chapter, Root folder missing."));
                }
                catch (DestinationAlreadyExistsException e)
                {
                    _logger.Warn(e, "Couldn't import chapter " + localWork);
                    importResults.Add(new ImportResult(importDecision, "Failed to import chapter, Destination already exists."));

                    _commandQueueManager.Push(new RescanSeriesCommand(localWork.Series.Id));
                }
                catch (RecycleBinException e)
                {
                    _logger.Warn(e, "Couldn't import chapter " + localWork);
                    _eventAggregator.PublishEvent(new ChapterImportFailedEvent(e, localWork, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import chapter, unable to move existing file to the Recycle Bin."));
                }
                catch (UnauthorizedAccessException e)
                {
                    _logger.Warn(e, "Couldn't import chapter " + localWork);
                    _eventAggregator.PublishEvent(new ChapterImportFailedEvent(e, localWork, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import chapter due to permission issues.", e.Message));
                }
                catch (Exception e)
                {
                    _logger.Warn(e, "Couldn't import chapter " + localWork);
                    importResults.Add(new ImportResult(importDecision, "Failed to import chapter", e.Message));
                }
            }

            importResults.AddRange(groupingResults);

            // Adding all the rejected decisions
            importResults.AddRange(decisions.Where(c => !c.Approved)
                                            .Select(d => new ImportResult(d, d.Rejections.Select(r => r.Message).ToArray())));

            return importResults;
        }

        private bool CoversOtherVolumeOfBatch(LocalWork localWork, List<ImportResult> importResults)
        {
            var batchFileIds = importResults.Where(r => r.WorkFile != null && r.ImportDecision.LocalWork.Works.Any(w => w.Kind == WorkKind.Volume && localWork.Works.All(l => l.Id != w.Id)))
                                            .Select(r => r.WorkFile.Id)
                                            .ToHashSet();

            if (batchFileIds.Empty() || localWork.Works.None(w => w.Kind == WorkKind.Volume))
            {
                return false;
            }

            var units = _workService.GetCoverage(localWork.Works).Units;

            return units.Any() && units.All(u => u.Files.Any(f => batchFileIds.Contains(f.Id)));
        }
    }
}
