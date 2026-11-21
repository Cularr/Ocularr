using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateReleaseGroup : IAggregateLocalWork
    {
        public int Order => 1;

        public LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            // Prefer ReleaseGroup from DownloadClient/Folder if they're not a volume pack
            var releaseGroup = GetReleaseGroup(localWork.DownloadClientChapterInfo, true);

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localWork.FolderChapterInfo, true);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localWork.FileChapterInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localWork.DownloadClientChapterInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localWork.FolderChapterInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = localWork.MediaInfo?.ReleaseGroup;
            }

            localWork.ReleaseGroup = releaseGroup;

            return localWork;
        }

        private string GetReleaseGroup(ParsedWorkInfo chapterInfo, bool skipFullVolume)
        {
            if (chapterInfo == null || (chapterInfo.FullVolume && skipFullVolume))
            {
                return null;
            }

            return chapterInfo.ReleaseGroup;
        }
    }
}
