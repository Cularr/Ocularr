using System.Collections.Generic;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications
{
    public abstract class LibraryScanNotificationBase<TSettings> : NotificationBase<TSettings>
        where TSettings : LibraryScanSettingsBase<TSettings>, new()
    {
        private readonly MediaServerUpdateQueue<TSettings, string> _updateQueue;
        private readonly Logger _logger;

        protected LibraryScanNotificationBase(ICacheManager cacheManager, Logger logger)
        {
            _updateQueue = new MediaServerUpdateQueue<TSettings, string>(cacheManager);
            _logger = logger;
        }

        protected abstract void Scan(Series series);

        protected abstract void ScanAllLibraries();

        public override void OnDownload(DownloadMessage message) => UpdateIfEnabled(message.Series);

        public override void OnImportComplete(ImportCompleteMessage message) => UpdateIfEnabled(message.Series);

        public override void OnRename(Series series, List<RenamedWorkFile> renamedFiles) => UpdateIfEnabled(series);

        public override void OnWorkFileDelete(ChapterDeleteMessage deleteMessage) => UpdateIfEnabled(deleteMessage.Series);

        public override void OnSeriesAdd(SeriesAddMessage message) => UpdateIfEnabled(message.Series);

        public override void OnChapterRetag(ChapterRetagMessage message) => UpdateIfEnabled(message.Series);

        public override void OnSeriesDelete(SeriesDeleteMessage deleteMessage)
        {
            if (deleteMessage.DeletedFiles)
            {
                UpdateIfEnabled(deleteMessage.Series);
            }
        }

        public override void ProcessQueue()
        {
            _updateQueue.ProcessQueue(QueueKey, items =>
            {
                if (!Settings.UpdateLibrary)
                {
                    return;
                }

                _logger.Debug("Performing {0} library scan for {1} series", Name, items.Count);

                if (Settings.ScanAllLibraries)
                {
                    ScanAllLibraries();
                    return;
                }

                items.ForEach(item => Scan(item.Series));
            });
        }

        private string QueueKey => $"{Definition?.Id}|{Settings.BaseUrl}";

        private void UpdateIfEnabled(Series series)
        {
            if (Settings.UpdateLibrary)
            {
                _logger.Debug("Scheduling {0} library scan for series {1} {2}", Name, series.Id, series.Title);
                _updateQueue.Add(QueueKey, series, "Scan");
            }
        }
    }
}
