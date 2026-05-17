using System.IO;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public static class SceneNameCalculator
    {
        public static string GetSceneName(LocalWork localWork)
        {
            var otherMediaFiles = localWork.OtherMediaFiles;
            var downloadClientInfo = localWork.DownloadClientChapterInfo;

            if (!otherMediaFiles && downloadClientInfo != null && !downloadClientInfo.FullVolume)
            {
                return FileExtensions.RemoveFileExtension(downloadClientInfo.ReleaseTitle);
            }

            var fileName = Path.GetFileNameWithoutExtension(localWork.Path.CleanFilePath());

            if (SceneChecker.IsSceneTitle(fileName))
            {
                return fileName;
            }

            var folderTitle = localWork.FolderChapterInfo?.ReleaseTitle;

            if (!otherMediaFiles &&
                localWork.FolderChapterInfo?.FullVolume == false &&
                folderTitle.IsNotNullOrWhiteSpace() &&
                SceneChecker.IsSceneTitle(folderTitle))
            {
                return folderTitle;
            }

            return null;
        }
    }
}
