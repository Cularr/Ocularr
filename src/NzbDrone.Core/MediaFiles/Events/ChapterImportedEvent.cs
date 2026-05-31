using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ChapterImportedEvent : IEvent
    {
        public LocalWork ChapterInfo { get; private set; }
        public WorkFile ImportedChapter { get; private set; }
        public List<DeletedWorkFile> OldFiles { get; private set; }
        public bool NewDownload { get; private set; }
        public DownloadClientItemClientInfo DownloadClientInfo { get; set; }
        public string DownloadId { get; private set; }

        public ChapterImportedEvent(LocalWork chapterInfo, WorkFile importedChapter, List<DeletedWorkFile> oldFiles, bool newDownload, DownloadClientItem downloadClientItem)
        {
            ChapterInfo = chapterInfo;
            ImportedChapter = importedChapter;
            OldFiles = oldFiles;
            NewDownload = newDownload;

            if (downloadClientItem != null)
            {
                DownloadClientInfo = downloadClientItem.DownloadClientInfo;
                DownloadId = downloadClientItem.DownloadId;
            }
        }
    }
}
