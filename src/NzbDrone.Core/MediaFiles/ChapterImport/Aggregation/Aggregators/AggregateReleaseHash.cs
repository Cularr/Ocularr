using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateReleaseHash : IAggregateLocalWork
    {
        public int Order => 1;

        public LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var releaseHash = GetReleaseHash(localWork.FileChapterInfo);

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localWork.DownloadClientChapterInfo);
            }

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localWork.FolderChapterInfo);
            }

            localWork.ReleaseHash = releaseHash;

            return localWork;
        }

        private string GetReleaseHash(ParsedWorkInfo chapterInfo)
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
