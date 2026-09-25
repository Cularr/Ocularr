using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.History
{
    public interface IHistoryService
    {
        PagingSpec<ChapterHistory> Paged(PagingSpec<ChapterHistory> pagingSpec, int[] languages, int[] qualities);
        ChapterHistory MostRecentForChapter(int chapterId);
        List<ChapterHistory> FindByChapterId(int chapterId);
        ChapterHistory MostRecentForDownloadId(string downloadId);
        ChapterHistory Get(int historyId);
        List<ChapterHistory> GetBySeries(int seriesId, ChapterHistoryEventType? eventType);
        List<ChapterHistory> GetByVolume(int seriesId, int volumeNumber, ChapterHistoryEventType? eventType);
        List<ChapterHistory> GetByChapter(int chapterId, ChapterHistoryEventType? eventType);
        List<ChapterHistory> Find(string downloadId, ChapterHistoryEventType eventType);
        List<ChapterHistory> FindByDownloadId(string downloadId);
        string FindDownloadId(ChapterImportedEvent trackedDownload);
        List<ChapterHistory> Since(DateTime date, ChapterHistoryEventType? eventType);
    }

    public class HistoryService : IHistoryService,
                                  IHandle<ChapterGrabbedEvent>,
                                  IHandle<ChapterImportedEvent>,
                                  IHandle<DownloadFailedEvent>,
                                  IHandle<ChapterFileDeletedEvent>,
                                  IHandle<ChapterFileRenamedEvent>,
                                  IHandle<SeriesDeletedEvent>,
                                  IHandle<DownloadIgnoredEvent>
    {
        private readonly IHistoryRepository _historyRepository;
        private readonly Logger _logger;

        public HistoryService(IHistoryRepository historyRepository, Logger logger)
        {
            _historyRepository = historyRepository;
            _logger = logger;
        }

        public PagingSpec<ChapterHistory> Paged(PagingSpec<ChapterHistory> pagingSpec, int[] languages, int[] qualities)
        {
            return _historyRepository.GetPaged(pagingSpec, languages, qualities);
        }

        public ChapterHistory MostRecentForChapter(int chapterId)
        {
            return _historyRepository.MostRecentForChapter(chapterId);
        }

        public List<ChapterHistory> FindByChapterId(int chapterId)
        {
            return _historyRepository.FindByChapterId(chapterId);
        }

        public ChapterHistory MostRecentForDownloadId(string downloadId)
        {
            return _historyRepository.MostRecentForDownloadId(downloadId);
        }

        public ChapterHistory Get(int historyId)
        {
            return _historyRepository.Get(historyId);
        }

        public List<ChapterHistory> GetBySeries(int seriesId, ChapterHistoryEventType? eventType)
        {
            return _historyRepository.GetBySeries(seriesId, eventType);
        }

        public List<ChapterHistory> GetByVolume(int seriesId, int volumeNumber, ChapterHistoryEventType? eventType)
        {
            return _historyRepository.GetByVolume(seriesId, volumeNumber, eventType);
        }

        public List<ChapterHistory> GetByChapter(int chapterId, ChapterHistoryEventType? eventType)
        {
            return _historyRepository.GetByChapter(chapterId, eventType);
        }

        public List<ChapterHistory> Find(string downloadId, ChapterHistoryEventType eventType)
        {
            return _historyRepository.FindByDownloadId(downloadId).Where(c => c.EventType == eventType).ToList();
        }

        public List<ChapterHistory> FindByDownloadId(string downloadId)
        {
            return _historyRepository.FindByDownloadId(downloadId);
        }

        public string FindDownloadId(ChapterImportedEvent trackedDownload)
        {
            _logger.Debug("Trying to find downloadId for {0} from history", trackedDownload.ImportedChapter.Path);

            var chapterIds = trackedDownload.ChapterInfo.Chapters.Select(c => c.Id).ToList();
            var allHistory = _historyRepository.FindDownloadHistory(trackedDownload.ChapterInfo.Series.Id, trackedDownload.ImportedChapter.Quality);

            // Find download related items for these chapters
            var chaptersHistory = allHistory.Where(h => chapterIds.Contains(h.ChapterId)).ToList();

            var processedDownloadId = chaptersHistory
                .Where(c => c.EventType != ChapterHistoryEventType.Grabbed && c.DownloadId != null)
                .Select(c => c.DownloadId);

            var stillDownloading = chaptersHistory.Where(c => c.EventType == ChapterHistoryEventType.Grabbed && !processedDownloadId.Contains(c.DownloadId)).ToList();

            string downloadId = null;

            if (stillDownloading.Any())
            {
                foreach (var matchingHistory in trackedDownload.ChapterInfo.Chapters.Select(e => stillDownloading.Where(c => c.ChapterId == e.Id).ToList()))
                {
                    if (matchingHistory.Count != 1)
                    {
                        return null;
                    }

                    var newDownloadId = matchingHistory.Single().DownloadId;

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
            foreach (var chapter in message.Chapter.Chapters)
            {
                var history = new ChapterHistory
                {
                    EventType = ChapterHistoryEventType.Grabbed,
                    Date = DateTime.UtcNow,
                    Quality = message.Chapter.ParsedChapterInfo.Quality,
                    SourceTitle = message.Chapter.Release.Title,
                    SeriesId = chapter.SeriesId,
                    ChapterId = chapter.Id,
                    DownloadId = message.DownloadId,
                    Languages = message.Chapter.Languages,
                };

                history.Data.Add("Indexer", message.Chapter.Release.Indexer);
                history.Data.Add("NzbInfoUrl", message.Chapter.Release.InfoUrl);
                history.Data.Add("ReleaseGroup", message.Chapter.ParsedChapterInfo.ReleaseGroup);
                history.Data.Add("Age", message.Chapter.Release.Age.ToString());
                history.Data.Add("AgeHours", message.Chapter.Release.AgeHours.ToString());
                history.Data.Add("AgeMinutes", message.Chapter.Release.AgeMinutes.ToString());
                history.Data.Add("PublishedDate", message.Chapter.Release.PublishDate.ToUniversalTime().ToString("s") + "Z");
                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.DownloadClientName);
                history.Data.Add("Size", message.Chapter.Release.Size.ToString());
                history.Data.Add("DownloadUrl", message.Chapter.Release.DownloadUrl);
                history.Data.Add("Guid", message.Chapter.Release.Guid);
                history.Data.Add("BakaId", message.Chapter.Release.BakaId.ToString());
                history.Data.Add("TvRageId", message.Chapter.Release.TvRageId.ToString());
                history.Data.Add("ImdbId", message.Chapter.Release.ImdbId);
                history.Data.Add("Protocol", ((int)message.Chapter.Release.DownloadProtocol).ToString());
                history.Data.Add("CustomFormatScore", message.Chapter.CustomFormatScore.ToString());
                history.Data.Add("SeriesMatchType", message.Chapter.SeriesMatchType.ToString());
                history.Data.Add("ReleaseSource", message.Chapter.ReleaseSource.ToString());
                history.Data.Add("IndexerFlags", message.Chapter.Release.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.Chapter.ParsedChapterInfo.ReleaseType.ToString());

                if (!message.Chapter.ParsedChapterInfo.ReleaseHash.IsNullOrWhiteSpace())
                {
                    history.Data.Add("ReleaseHash", message.Chapter.ParsedChapterInfo.ReleaseHash);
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

            foreach (var chapter in message.ChapterInfo.Chapters)
            {
                var history = new ChapterHistory
                {
                    EventType = ChapterHistoryEventType.DownloadFolderImported,
                    Date = DateTime.UtcNow,
                    Quality = message.ChapterInfo.Quality,
                    SourceTitle = message.ImportedChapter.SceneName ?? Path.GetFileNameWithoutExtension(message.ChapterInfo.Path),
                    SeriesId = message.ImportedChapter.SeriesId,
                    ChapterId = chapter.Id,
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
            foreach (var chapterId in message.ChapterIds)
            {
                var history = new ChapterHistory
                {
                    EventType = ChapterHistoryEventType.DownloadFailed,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    SeriesId = message.SeriesId,
                    ChapterId = chapterId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.TrackedDownload?.DownloadItem.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("Source", message.Source);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteChapter?.ParsedChapterInfo?.ReleaseGroup ?? message.Data.GetValueOrDefault(ChapterHistory.RELEASE_GROUP));
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString() ?? message.Data.GetValueOrDefault(ChapterHistory.SIZE));
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteChapter?.Release?.Indexer ?? message.Data.GetValueOrDefault(ChapterHistory.INDEXER));

                _historyRepository.Insert(history);
            }
        }

        public void Handle(ChapterFileDeletedEvent message)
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

            foreach (var chapter in message.ChapterFile.Chapters.Value)
            {
                var history = new ChapterHistory
                {
                    EventType = ChapterHistoryEventType.ChapterFileDeleted,
                    Date = DateTime.UtcNow,
                    Quality = message.ChapterFile.Quality,
                    SourceTitle = message.ChapterFile.Path,
                    SeriesId = message.ChapterFile.SeriesId,
                    ChapterId = chapter.Id,
                    Languages = message.ChapterFile.Languages
                };

                history.Data.Add("Reason", message.Reason.ToString());
                history.Data.Add("ReleaseGroup", message.ChapterFile.ReleaseGroup);
                history.Data.Add("Size", message.ChapterFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.ChapterFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.ChapterFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(ChapterFileRenamedEvent message)
        {
            var sourcePath = message.OriginalPath;
            var sourceRelativePath = message.Series.Path.GetRelativePath(message.OriginalPath);
            var path = Path.Combine(message.Series.Path, message.ChapterFile.RelativePath);
            var relativePath = message.ChapterFile.RelativePath;

            foreach (var chapter in message.ChapterFile.Chapters.Value)
            {
                var history = new ChapterHistory
                {
                    EventType = ChapterHistoryEventType.ChapterFileRenamed,
                    Date = DateTime.UtcNow,
                    Quality = message.ChapterFile.Quality,
                    SourceTitle = message.OriginalPath,
                    SeriesId = message.ChapterFile.SeriesId,
                    ChapterId = chapter.Id,
                    Languages = message.ChapterFile.Languages
                };

                history.Data.Add("SourcePath", sourcePath);
                history.Data.Add("SourceRelativePath", sourceRelativePath);
                history.Data.Add("Path", path);
                history.Data.Add("RelativePath", relativePath);
                history.Data.Add("ReleaseGroup", message.ChapterFile.ReleaseGroup);
                history.Data.Add("Size", message.ChapterFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.ChapterFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.ChapterFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(DownloadIgnoredEvent message)
        {
            var historyToAdd = new List<ChapterHistory>();

            foreach (var chapterId in message.ChapterIds)
            {
                var history = new ChapterHistory
                {
                    EventType = ChapterHistoryEventType.DownloadIgnored,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    SeriesId = message.SeriesId,
                    ChapterId = chapterId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClientInfo.Type);
                history.Data.Add("DownloadClientName", message.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteChapter?.ParsedChapterInfo?.ReleaseGroup);
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString());
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteChapter?.Release?.Indexer);
                history.Data.Add("ReleaseType", message.TrackedDownload?.RemoteChapter?.ParsedChapterInfo?.ReleaseType.ToString());

                historyToAdd.Add(history);
            }

            _historyRepository.InsertMany(historyToAdd);
        }

        public void Handle(SeriesDeletedEvent message)
        {
            _historyRepository.DeleteForSeries(message.Series.Select(m => m.Id).ToList());
        }

        public List<ChapterHistory> Since(DateTime date, ChapterHistoryEventType? eventType)
        {
            return _historyRepository.Since(date, eventType);
        }
    }
}
