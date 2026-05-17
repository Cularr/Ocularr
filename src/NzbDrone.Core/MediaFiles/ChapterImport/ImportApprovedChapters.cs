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

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IImportApprovedChapters
    {
        List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto);
    }

    public class ImportApprovedChapters : IImportApprovedChapters
    {
        private readonly IUpgradeMediaFiles _chapterFileUpgrader;
        private readonly IMediaFileService _mediaFileService;
        private readonly IExtraService _extraService;
        private readonly IExistingExtraFiles _existingExtraFiles;
        private readonly IDiskProvider _diskProvider;
        private readonly IHistoryService _historyService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly ISplitChapterGroupingService _splitChapterGroupingService;
        private readonly IComicTagService _comicTagService;
        private readonly Logger _logger;

        public ImportApprovedChapters(IUpgradeMediaFiles chapterFileUpgrader,
                                      IMediaFileService mediaFileService,
                                      IExtraService extraService,
                                      IExistingExtraFiles existingExtraFiles,
                                      IDiskProvider diskProvider,
                                      IHistoryService historyService,
                                      IEventAggregator eventAggregator,
                                      IManageCommandQueue commandQueueManager,
                                      ISplitChapterGroupingService splitChapterGroupingService,
                                      IComicTagService comicTagService,
                                      Logger logger)
        {
            _chapterFileUpgrader = chapterFileUpgrader;
            _mediaFileService = mediaFileService;
            _extraService = extraService;
            _existingExtraFiles = existingExtraFiles;
            _diskProvider = diskProvider;
            _historyService = historyService;
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
            _splitChapterGroupingService = splitChapterGroupingService;
            _comicTagService = comicTagService;
            _logger = logger;
        }

        public List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto)
        {
            var qualifiedImports = decisions
                .Where(decision => decision.Approved)
                .GroupBy(decision => decision.LocalWork.Series.Id)
                .SelectMany(group => group
                    .OrderByDescending(decision => decision.LocalWork.Quality, new QualityModelComparer(group.First().LocalWork.Series.QualityProfile))
                    .ThenByDescending(decision => decision.LocalWork.Size))
                .ToList();

            var importResults = new List<ImportResult>();

            var splitLocalWorks = qualifiedImports.Select(d => d.LocalWork).ToList();
            var splitGroups = _splitChapterGroupingService.GroupSplitChapters(splitLocalWorks);
            var rejectedByGrouping = new HashSet<string>();

            foreach (var group in splitGroups)
            {
                if (!_splitChapterGroupingService.ValidateSplitGroup(group))
                {
                    foreach (var part in group.Parts)
                    {
                        rejectedByGrouping.Add(part.Path);
                    }
                }
            }

            if (rejectedByGrouping.Count > 0)
            {
                var rejected = qualifiedImports.Where(d => rejectedByGrouping.Contains(d.LocalWork.Path)).ToList();
                foreach (var d in rejected)
                {
                    importResults.Add(new ImportResult(d, "Incomplete split chapter group — not all parts are present"));
                }

                qualifiedImports = qualifiedImports.Where(d => !rejectedByGrouping.Contains(d.LocalWork.Path)).ToList();
            }

            foreach (var importDecision in qualifiedImports.OrderBy(e => e.LocalWork.Chapters.Select(chapter => chapter.ChapterNumber).MinOrDefault())
                                                           .ThenByDescending(e => e.LocalWork.Size)
                                                           .ThenBy(e => e.LocalWork.FileChapterInfo?.SplitPart ?? e.LocalWork.FolderChapterInfo?.SplitPart ?? 0))
            {
                var localWork = importDecision.LocalWork;
                var oldFiles = new List<DeletedChapterFile>();

                try
                {
                    // check if already imported
                    if (importResults.SelectMany(r => r.ImportDecision.LocalWork.Chapters)
                                         .Select(e => e.Id)
                                         .Intersect(localWork.Chapters.Select(e => e.Id))
                                         .Any())
                    {
                        importResults.Add(new ImportResult(importDecision, "Chapter has already been imported"));
                        continue;
                    }

                    var chapterFile = localWork.ToChapterFile();
                    chapterFile.Size = _diskProvider.GetFileSize(localWork.Path);

                    var splitChapterInfo = localWork.DownloadClientChapterInfo ?? localWork.FolderChapterInfo ?? localWork.FileChapterInfo;
                    chapterFile.IsSplitPart = splitChapterInfo?.IsSplitChapter ?? false;
                    chapterFile.SplitPart = splitChapterInfo?.SplitPart;
                    chapterFile.SplitTotal = splitChapterInfo?.SplitTotal;

                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var grabHistory = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                            .OrderByDescending(h => h.Date)
                            .FirstOrDefault(h => h.EventType == ChapterHistoryEventType.Grabbed);

                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            chapterFile.IndexerFlags = flags;
                        }

                        // Prefer the release type from the grabbed history
                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("releaseType"), true, out ReleaseType releaseType) &&
                            releaseType != ReleaseType.Unknown)
                        {
                            chapterFile.ReleaseType = releaseType;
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
                                chapterFile.OriginalFilePath = outputDirectory.GetRelativePath(localWork.Path);
                            }
                        }

                        oldFiles = _chapterFileUpgrader.UpgradeChapterFile(chapterFile, localWork, copyOnly).OldFiles;
                    }
                    else
                    {
                        // Delete existing files from the DB mapped to this path
                        var previousFiles = _mediaFileService.GetFilesWithRelativePath(localWork.Series.Id, chapterFile.RelativePath);

                        foreach (var previousFile in previousFiles)
                        {
                            _mediaFileService.Delete(previousFile, DeleteMediaFileReason.ManualOverride);
                        }
                    }

                    chapterFile = _mediaFileService.Add(chapterFile);
                    importResults.Add(new ImportResult(importDecision, chapterFile));

                    if (newDownload)
                    {
                        if (localWork.ScriptImported)
                        {
                            _existingExtraFiles.ImportExtraFiles(localWork.Series, localWork.PossibleExtraFiles, localWork.FileNameBeforeRename);

                            if (localWork.FileNameBeforeRename != chapterFile.RelativePath)
                            {
                                _extraService.MoveFilesAfterRename(localWork.Series, chapterFile);
                            }
                        }

                        if (!localWork.ScriptImported || localWork.ShouldImportExtras)
                        {
                            _extraService.ImportChapter(localWork, chapterFile, copyOnly);
                        }
                    }

                    _eventAggregator.PublishEvent(new ChapterImportedEvent(localWork, chapterFile, oldFiles, newDownload, downloadClientItem));

                    try
                    {
                        _comicTagService.WriteTags(chapterFile, newDownload);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to write metadata tags for {0}", chapterFile.Path);
                    }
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
                catch (Exception e)
                {
                    _logger.Warn(e, "Couldn't import chapter " + localWork);
                    importResults.Add(new ImportResult(importDecision, "Failed to import chapter"));
                }
            }

            // Adding all the rejected decisions
            importResults.AddRange(decisions.Where(c => !c.Approved)
                                            .Select(d => new ImportResult(d, d.Rejections.Select(r => r.Message).ToArray())));

            return importResults;
        }
    }
}
