using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Validation;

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

        public override void OnDownload(DownloadMessage message)
        {
            UpdateIfEnabled(message.Series);
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            UpdateIfEnabled(message.Series);
        }

        public override void OnRename(Series series, List<RenamedWorkFile> renamedFiles)
        {
            UpdateIfEnabled(series);
        }

        public override void OnWorkFileDelete(ChapterDeleteMessage deleteMessage)
        {
            UpdateIfEnabled(deleteMessage.Series);
        }

        public override void OnSeriesAdd(SeriesAddMessage message)
        {
            UpdateIfEnabled(message.Series);
        }

        public override void OnChapterRetag(ChapterRetagMessage message)
        {
            UpdateIfEnabled(message.Series);
        }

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

        protected void Requeue(Series series)
        {
            _updateQueue.Add(QueueKey, series, "Scan");
        }

        protected List<Series> FilterVolumeFolderSeries(IEnumerable<Series> series)
        {
            return series.Where(s => s.VolumeFolder && (Definition.Tags.Empty() || Definition.Tags.Intersect(s.Tags).Any())).ToList();
        }

        protected NzbDroneValidationFailure VolumeFolderWarning(ILocalizationService localizationService, int count)
        {
            return new NzbDroneValidationFailure(string.Empty, localizationService.GetLocalizedString("NotificationsValidationVolumeFolders", new Dictionary<string, object> { { "serviceName", Name }, { "count", count } }))
            {
                IsWarning = true
            };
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
