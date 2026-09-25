using System;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ChapterImportFailedEvent : IEvent
    {
        public Exception Exception { get; set; }
        public LocalChapter ChapterInfo { get; }
        public bool NewDownload { get; }
        public DownloadClientItemClientInfo DownloadClientInfo { get;  }
        public string DownloadId { get; }

        public ChapterImportFailedEvent(Exception exception, LocalChapter chapterInfo, bool newDownload, DownloadClientItem downloadClientItem)
        {
            Exception = exception;
            ChapterInfo = chapterInfo;
            NewDownload = newDownload;

            if (downloadClientItem != null)
            {
                DownloadClientInfo = downloadClientItem.DownloadClientInfo;
                DownloadId = downloadClientItem.DownloadId;
            }
        }
    }
}
