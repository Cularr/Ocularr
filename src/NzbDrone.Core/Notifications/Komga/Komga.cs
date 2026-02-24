using System.Collections.Generic;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Komga
{
    public class Komga : NotificationBase<KomgaSettings>
    {
        private readonly IKomgaService _komgaService;
        private readonly MediaServerUpdateQueue<Komga, string> _updateQueue;
        private readonly Logger _logger;

        public Komga(IKomgaService komgaService, ICacheManager cacheManager, Logger logger)
        {
            _komgaService = komgaService;
            _updateQueue = new MediaServerUpdateQueue<Komga, string>(cacheManager);
            _logger = logger;
        }

        public override string Link => "https://komga.org/";
        public override string Name => "Komga";

        public override void OnDownload(DownloadMessage message) => UpdateIfEnabled(message.Series, "Scan");

        public override void OnImportComplete(ImportCompleteMessage message) => UpdateIfEnabled(message.Series, "Scan");

        public override void OnRename(Series series, List<RenamedChapterFile> renamedFiles) => UpdateIfEnabled(series, "Scan");

        public override void OnChapterFileDelete(ChapterDeleteMessage deleteMessage) => UpdateIfEnabled(deleteMessage.Series, "Scan");

        public override void OnSeriesAdd(SeriesAddMessage message) => UpdateIfEnabled(message.Series, "Scan");

        public override void OnChapterRetag(ChapterRetagMessage message) => UpdateIfEnabled(message.Series, "Scan");

        public override void OnSeriesDelete(SeriesDeleteMessage deleteMessage)
        {
            if (deleteMessage.DeletedFiles)
            {
                UpdateIfEnabled(deleteMessage.Series, "Scan");
            }
        }

        public override void ProcessQueue()
        {
            _updateQueue.ProcessQueue(Settings.Host, (items) =>
            {
                if (Settings.UpdateLibrary)
                {
                    _logger.Debug("Performing library scan for {0} series", items.Count);

                    if (Settings.ScanAllLibraries)
                    {
                        _komgaService.ScanAllLibraries(Settings);
                    }
                    else
                    {
                        items.ForEach(item =>
                        {
                            _komgaService.Scan(Settings, item.Series);
                        });
                    }
                }
            });
        }

        private void UpdateIfEnabled(Series series, string updateType)
        {
            if (Settings.UpdateLibrary)
            {
                _logger.Debug("Scheduling library scan for series {0} {1}", series.Id, series.Title);
                _updateQueue.Add(Settings.Host, series, updateType);
            }
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();
            failures.AddIfNotNull(_komgaService.Test(Settings));
            return new ValidationResult(failures);
        }
    }
}
