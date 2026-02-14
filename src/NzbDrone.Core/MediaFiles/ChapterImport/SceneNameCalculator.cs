using System.IO;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public static class SceneNameCalculator
    {
        public static string GetSceneName(LocalChapter localChapter)
        {
            var otherMediaFiles = localChapter.OtherMediaFiles;
            var downloadClientInfo = localChapter.DownloadClientChapterInfo;

            if (!otherMediaFiles && downloadClientInfo != null && !downloadClientInfo.FullVolume)
            {
                return FileExtensions.RemoveFileExtension(downloadClientInfo.ReleaseTitle);
            }

            var fileName = Path.GetFileNameWithoutExtension(localChapter.Path.CleanFilePath());

            if (SceneChecker.IsSceneTitle(fileName))
            {
                return fileName;
            }

            var folderTitle = localChapter.FolderChapterInfo?.ReleaseTitle;

            if (!otherMediaFiles &&
                localChapter.FolderChapterInfo?.FullVolume == false &&
                folderTitle.IsNotNullOrWhiteSpace() &&
                SceneChecker.IsSceneTitle(folderTitle))
            {
                return folderTitle;
            }

            return null;
        }
    }
}
