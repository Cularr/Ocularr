using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateReleaseHash : IAggregateLocalChapter
    {
        public int Order => 1;

        public LocalChapter Aggregate(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var releaseHash = GetReleaseHash(localChapter.FileChapterInfo);

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localChapter.DownloadClientChapterInfo);
            }

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localChapter.FolderChapterInfo);
            }

            localChapter.ReleaseHash = releaseHash;

            return localChapter;
        }

        private string GetReleaseHash(ParsedChapterInfo chapterInfo)
        {
            // ReleaseHash doesn't make sense for a FullVolume, since hashes should be specific to a file
            if (chapterInfo == null || chapterInfo.FullVolume)
            {
                return null;
            }

            return chapterInfo.ReleaseHash;
        }
    }
}
