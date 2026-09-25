using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateReleaseGroup : IAggregateLocalChapter
    {
        public int Order => 1;

        public LocalChapter Aggregate(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            // Prefer ReleaseGroup from DownloadClient/Folder if they're not a volume pack
            var releaseGroup = GetReleaseGroup(localChapter.DownloadClientChapterInfo, true);

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localChapter.FolderChapterInfo, true);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localChapter.FileChapterInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localChapter.DownloadClientChapterInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localChapter.FolderChapterInfo, false);
            }

            localChapter.ReleaseGroup = releaseGroup;

            return localChapter;
        }

        private string GetReleaseGroup(ParsedChapterInfo chapterInfo, bool skipFullVolume)
        {
            if (chapterInfo == null || (chapterInfo.FullVolume && skipFullVolume))
            {
                return null;
            }

            return chapterInfo.ReleaseGroup;
        }
    }
}
