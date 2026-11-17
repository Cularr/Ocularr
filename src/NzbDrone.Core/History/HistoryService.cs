using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.History
{
    public interface IHistoryService
    {
        PagingSpec<WorkHistory> Paged(PagingSpec<WorkHistory> pagingSpec, int[] languages, int[] qualities);
        WorkHistory MostRecentForWork(int workId);
        List<WorkHistory> FindByWorkId(int workId);
        List<ImportedGrab> FindImportedGrabs(int workId);
        WorkHistory MostRecentForDownloadId(string downloadId);
        WorkHistory Get(int historyId);
        List<WorkHistory> GetBySeries(int seriesId, WorkHistoryEventType? eventType);
        List<WorkHistory> GetByVolume(int seriesId, int volumeWorkId, WorkHistoryEventType? eventType);
        List<WorkHistory> GetByYear(int seriesId, int year, WorkHistoryEventType? eventType);
        List<WorkHistory> GetByWork(int workId, WorkHistoryEventType? eventType);
        List<WorkHistory> Find(string downloadId, WorkHistoryEventType eventType);
        List<WorkHistory> FindByDownloadId(string downloadId);
        string FindDownloadId(ChapterImportedEvent trackedDownload);
        List<WorkHistory> Since(DateTime date, WorkHistoryEventType? eventType);
    }

    public class HistoryService : IHistoryService,
                                  IHandle<ChapterGrabbedEvent>,
                                  IHandle<ChapterImportedEvent>,
                                  IHandle<DownloadFailedEvent>,
                                  IHandle<WorkFileDeletedEvent>,
                                  IHandle<WorkFileRenamedEvent>,
                                  IHandle<WorkFileRetaggedEvent>,
                                  IHandle<SeriesDeletedEvent>,
                                  IHandle<DownloadIgnoredEvent>
    {
        private readonly IHistoryRepository _historyRepository;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public HistoryService(IHistoryRepository historyRepository, IWorkService workService, Logger logger)
        {
            _historyRepository = historyRepository;
            _workService = workService;
            _logger = logger;
        }

        public PagingSpec<WorkHistory> Paged(PagingSpec<WorkHistory> pagingSpec, int[] languages, int[] qualities)
        {
            return _historyRepository.GetPaged(pagingSpec, languages, qualities);
        }

        public WorkHistory MostRecentForWork(int workId)
        {
            return _historyRepository.MostRecentForWork(workId);
        }

        public List<WorkHistory> FindByWorkId(int workId)
        {
            return _historyRepository.FindByWorkId(workId);
        }

        public List<ImportedGrab> FindImportedGrabs(int workId)
        {
            return _historyRepository.FindImportedGrabs(workId);
        }

        public WorkHistory MostRecentForDownloadId(string downloadId)
        {
            return _historyRepository.MostRecentForDownloadId(downloadId);
        }

        public WorkHistory Get(int historyId)
        {
            return _historyRepository.Get(historyId);
        }

        public List<WorkHistory> GetBySeries(int seriesId, WorkHistoryEventType? eventType)
        {
            return _historyRepository.GetBySeries(seriesId, eventType);
        }

        public List<WorkHistory> GetByVolume(int seriesId, int volumeWorkId, WorkHistoryEventType? eventType)
        {
            return _historyRepository.GetByVolume(seriesId, volumeWorkId, eventType);
        }

        public List<WorkHistory> GetByYear(int seriesId, int year, WorkHistoryEventType? eventType)
        {
            return _historyRepository.GetByYear(seriesId, year, eventType);
        }

        public List<WorkHistory> GetByWork(int workId, WorkHistoryEventType? eventType)
        {
            return _historyRepository.GetByWork(workId, eventType);
        }

        public List<WorkHistory> Find(string downloadId, WorkHistoryEventType eventType)
        {
            return _historyRepository.FindByDownloadId(downloadId).Where(c => c.EventType == eventType).ToList();
        }

        public List<WorkHistory> FindByDownloadId(string downloadId)
        {
            return _historyRepository.FindByDownloadId(downloadId);
        }

        public string FindDownloadId(ChapterImportedEvent trackedDownload)
        {
            _logger.Debug("Trying to find downloadId for {0} from history", trackedDownload.ImportedChapter.Path);

            var seriesWorks = _workService.GetSeriesWorks(trackedDownload.ChapterInfo.Series.Id);
            var workIds = seriesWorks.GetRelatedIds(trackedDownload.ChapterInfo.Works);
            var allHistory = _historyRepository.FindDownloadHistory(trackedDownload.ChapterInfo.Series.Id, trackedDownload.ImportedChapter.Quality);

            // Find download related items for these chapters
            var chaptersHistory = allHistory.Where(h => workIds.Contains(h.WorkId)).ToList();

            var processedDownloadId = chaptersHistory
                .Where(c => c.EventType != WorkHistoryEventType.Grabbed && c.DownloadId != null)
                .Select(c => c.DownloadId);

            var stillDownloading = chaptersHistory.Where(c => c.EventType == WorkHistoryEventType.Grabbed && !processedDownloadId.Contains(c.DownloadId)).ToList();

            string downloadId = null;

            if (stillDownloading.Any())
            {
                foreach (var matchingHistory in trackedDownload.ChapterInfo.Works.Select(e => stillDownloading.Where(c => seriesWorks.GetRelatedIds(new[] { e }).Contains(c.WorkId)).Select(c => c.DownloadId).Distinct().ToList()))
                {
                    if (matchingHistory.Count != 1)
                    {
                        return null;
                    }

                    var newDownloadId = matchingHistory.Single();

                    if (downloadId == null || downloadId == newDownloadId)
                    {
                        downloadId = newDownloadId;
                    }
                    else
                    {
                        return null;
                    }
                }
            }

            return downloadId;
        }

        public void Handle(ChapterGrabbedEvent message)
        {
            foreach (var chapter in message.Chapter.Works)
            {
                var history = new WorkHistory
                {
                    EventType = WorkHistoryEventType.Grabbed,
                    Date = DateTime.UtcNow,
                    Quality = message.Chapter.ParsedWorkInfo.Quality,
                    SourceTitle = message.Chapter.Release.Title,
                    SeriesId = chapter.SeriesId,
                    WorkId = chapter.Id,
                    DownloadId = message.DownloadId,
                    Languages = message.Chapter.Languages,
                };

                history.Data.Add("Indexer", message.Chapter.Release.Indexer);
                history.Data.Add("NzbInfoUrl", message.Chapter.Release.InfoUrl);
                history.Data.Add("ReleaseGroup", message.Chapter.ParsedWorkInfo.ReleaseGroup);
                history.Data.Add("Age", message.Chapter.Release.Age.ToString());
                history.Data.Add("AgeHours", message.Chapter.Release.AgeHours.ToString());
                history.Data.Add("AgeMinutes", message.Chapter.Release.AgeMinutes.ToString());
                history.Data.Add("PublishedDate", message.Chapter.Release.PublishDate.ToUniversalTime().ToString("s") + "Z");
                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.DownloadClientName);
                history.Data.Add("Size", message.Chapter.Release.Size.ToString());
                history.Data.Add("DownloadUrl", message.Chapter.Release.DownloadUrl);
                history.Data.Add("Guid", message.Chapter.Release.Guid);
                history.Data.Add("ForeignSeriesId", message.Chapter.Release.ForeignSeriesId.ToString());
                history.Data.Add("Protocol", message.Chapter.Release.DownloadProtocol.Id);
                history.Data.Add("CustomFormatScore", message.Chapter.CustomFormatScore.ToString());
                history.Data.Add("SeriesMatchType", message.Chapter.SeriesMatchType.ToString());
                history.Data.Add("ReleaseSource", message.Chapter.ReleaseSource.ToString());
                history.Data.Add("IndexerFlags", message.Chapter.Release.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.Chapter.ParsedWorkInfo.ReleaseType.ToString());

                if (!message.Chapter.ParsedWorkInfo.ReleaseHash.IsNullOrWhiteSpace())
                {
                    history.Data.Add("ReleaseHash", message.Chapter.ParsedWorkInfo.ReleaseHash);
                }

                if (message.Chapter.Release is TorrentInfo torrentRelease)
                {
                    history.Data.Add("TorrentInfoHash", torrentRelease.InfoHash);
                }

                _historyRepository.Insert(history);
            }
        }

        public void Handle(ChapterImportedEvent message)
        {
            if (!message.NewDownload)
            {
                return;
            }

            var downloadId = message.DownloadId;

            if (downloadId.IsNullOrWhiteSpace())
            {
                downloadId = FindDownloadId(message);
            }

            foreach (var chapter in message.ChapterInfo.Works)
            {
                var history = new WorkHistory
                {
                    EventType = WorkHistoryEventType.DownloadFolderImported,
                    Date = DateTime.UtcNow,
                    Quality = message.ChapterInfo.Quality,
                    SourceTitle = message.ImportedChapter.SceneName ?? Path.GetFileNameWithoutExtension(message.ChapterInfo.Path),
                    SeriesId = message.ImportedChapter.SeriesId,
                    WorkId = chapter.Id,
                    DownloadId = downloadId,
                    Languages = message.ChapterInfo.Languages
                };

                history.Data.Add("FileId", message.ImportedChapter.Id.ToString());
                history.Data.Add("DroppedPath", message.ChapterInfo.Path);
                history.Data.Add("ImportedPath", Path.Combine(message.ChapterInfo.Series.Path, message.ImportedChapter.RelativePath));
                history.Data.Add("DownloadClient", message.DownloadClientInfo?.Type);
                history.Data.Add("DownloadClientName", message.DownloadClientInfo?.Name);
                history.Data.Add("ReleaseGroup", message.ChapterInfo.ReleaseGroup);
                history.Data.Add("CustomFormatScore", message.ChapterInfo.CustomFormatScore.ToString());
                history.Data.Add("Size", message.ChapterInfo.Size.ToString());
                history.Data.Add("IndexerFlags", message.ImportedChapter.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.ImportedChapter.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(DownloadFailedEvent message)
        {
            foreach (var workId in message.WorkIds)
            {
                var history = new WorkHistory
                {
                    EventType = WorkHistoryEventType.DownloadFailed,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    SeriesId = message.SeriesId,
                    WorkId = workId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.TrackedDownload?.DownloadItem.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("Source", message.Source);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteWork?.ParsedWorkInfo?.ReleaseGroup ?? message.Data.GetValueOrDefault(WorkHistory.RELEASE_GROUP));
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString() ?? message.Data.GetValueOrDefault(WorkHistory.SIZE));
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteWork?.Release?.Indexer ?? message.Data.GetValueOrDefault(WorkHistory.INDEXER));

                _historyRepository.Insert(history);
            }
        }

        public void Handle(WorkFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.NoLinkedChapters)
            {
                _logger.Debug("Removing chapter file from DB as part of cleanup routine, not creating history event.");
                return;
            }
            else if (message.Reason == DeleteMediaFileReason.ManualOverride)
            {
                _logger.Debug("Removing chapter file from DB as part of manual override of existing file, not creating history event.");
                return;
            }

            foreach (var chapter in message.WorkFile.Works.Value)
            {
                var history = new WorkHistory
                {
                    EventType = WorkHistoryEventType.WorkFileDeleted,
                    Date = DateTime.UtcNow,
                    Quality = message.WorkFile.Quality,
                    SourceTitle = message.WorkFile.Path,
                    SeriesId = message.WorkFile.SeriesId,
                    WorkId = chapter.Id,
                    Languages = message.WorkFile.Languages
                };

                history.Data.Add("Reason", message.Reason.ToString());
                history.Data.Add("ReleaseGroup", message.WorkFile.ReleaseGroup);
                history.Data.Add("Size", message.WorkFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.WorkFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.WorkFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(WorkFileRenamedEvent message)
        {
            var sourcePath = message.OriginalPath;
            var sourceRelativePath = message.OriginalRelativePath ?? message.Series.Path.GetRelativePath(message.OriginalPath);
            var path = Path.Combine(message.Series.Path, message.WorkFile.RelativePath);
            var relativePath = message.WorkFile.RelativePath;

            foreach (var chapter in message.WorkFile.Works.Value)
            {
                var history = new WorkHistory
                {
                    EventType = WorkHistoryEventType.WorkFileRenamed,
                    Date = DateTime.UtcNow,
                    Quality = message.WorkFile.Quality,
                    SourceTitle = message.OriginalPath,
                    SeriesId = message.WorkFile.SeriesId,
                    WorkId = chapter.Id,
                    Languages = message.WorkFile.Languages
                };

                history.Data.Add("SourcePath", sourcePath);
                history.Data.Add("SourceRelativePath", sourceRelativePath);
                history.Data.Add("Path", path);
                history.Data.Add("RelativePath", relativePath);
                history.Data.Add("ReleaseGroup", message.WorkFile.ReleaseGroup);
                history.Data.Add("Size", message.WorkFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.WorkFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.WorkFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(WorkFileRetaggedEvent message)
        {
            var path = Path.Combine(message.Series.Path, message.WorkFile.RelativePath);

            foreach (var chapter in message.WorkFile.Works.Value)
            {
                var history = new WorkHistory
                {
                    EventType = WorkHistoryEventType.WorkFileRetagged,
                    Date = DateTime.UtcNow,
                    Quality = message.WorkFile.Quality,
                    SourceTitle = path,
                    SeriesId = message.WorkFile.SeriesId,
                    WorkId = chapter.Id,
                    Languages = message.WorkFile.Languages
                };

                history.Data.Add("TagsScrubbed", message.Scrubbed.ToString());
                history.Data.Add("ReleaseGroup", message.WorkFile.ReleaseGroup);
                history.Data.Add("Diff", STJson.ToJson(message.Diff.Select(x => new
                {
                    Field = x.Key,
                    OldValue = x.Value.Item1,
                    NewValue = x.Value.Item2
                })));

                _historyRepository.Insert(history);
            }
        }

        public void Handle(DownloadIgnoredEvent message)
        {
            var historyToAdd = new List<WorkHistory>();

            foreach (var workId in message.WorkIds)
            {
                var history = new WorkHistory
                {
                    EventType = WorkHistoryEventType.DownloadIgnored,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    SeriesId = message.SeriesId,
                    WorkId = workId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClientInfo.Type);
                history.Data.Add("DownloadClientName", message.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteWork?.ParsedWorkInfo?.ReleaseGroup);
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString());
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteWork?.Release?.Indexer);
                history.Data.Add("ReleaseType", message.TrackedDownload?.RemoteWork?.ParsedWorkInfo?.ReleaseType.ToString());

                historyToAdd.Add(history);
            }

            _historyRepository.InsertMany(historyToAdd);
        }

        public void Handle(SeriesDeletedEvent message)
        {
            _historyRepository.DeleteForSeries(message.Series.Select(m => m.Id).ToList());
        }

        public List<WorkHistory> Since(DateTime date, WorkHistoryEventType? eventType)
        {
            return _historyRepository.Since(date, eventType);
        }
    }
}
