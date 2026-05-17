using System.Collections.Generic;
using System.IO;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateChapters : IAggregateLocalWork
    {
        public int Order => 1;

        private readonly IParsingService _parsingService;

        public AggregateChapters(IParsingService parsingService)
        {
            _parsingService = parsingService;
        }

        public LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            localWork.Chapters = GetChapters(localWork);

            return localWork;
        }

        private ParsedWorkInfo GetBestChapterInfo(LocalWork localWork)
        {
            var parsedWorkInfo = localWork.FileChapterInfo;
            var downloadClientChapterInfo = localWork.DownloadClientChapterInfo;
            var folderChapterInfo = localWork.FolderChapterInfo;

            if (!localWork.OtherMediaFiles && !SceneChecker.IsSceneTitle(Path.GetFileNameWithoutExtension(localWork.Path)))
            {
                if (downloadClientChapterInfo != null &&
                    !downloadClientChapterInfo.FullVolume &&
                    PreferOtherChapterInfo(parsedWorkInfo, downloadClientChapterInfo))
                {
                    parsedWorkInfo = localWork.DownloadClientChapterInfo;
                }
                else if (folderChapterInfo != null &&
                         !folderChapterInfo.FullVolume &&
                         PreferOtherChapterInfo(parsedWorkInfo, folderChapterInfo))
                {
                    parsedWorkInfo = localWork.FolderChapterInfo;
                }
            }

            if (parsedWorkInfo == null)
            {
                parsedWorkInfo = GetSpecialChapterInfo(localWork, parsedWorkInfo);
            }

            return parsedWorkInfo;
        }

        private ParsedWorkInfo GetSpecialChapterInfo(LocalWork localWork, ParsedWorkInfo parsedWorkInfo)
        {
            var title = Path.GetFileNameWithoutExtension(localWork.Path);
            var specialChapterInfo = _parsingService.ParseSpecialChapterTitle(parsedWorkInfo, title, localWork.Series);

            return specialChapterInfo;
        }

        private List<Chapter> GetChapters(LocalWork localWork)
        {
            var bestChapterInfoForChapters = GetBestChapterInfo(localWork);
            var isMediaFile = MediaFileExtensions.Extensions.Contains(Path.GetExtension(localWork.Path));

            if (bestChapterInfoForChapters == null)
            {
                return new List<Chapter>();
            }

            if (ValidateParsedWorkInfo.ValidateForSeriesType(bestChapterInfoForChapters, localWork.Series, isMediaFile))
            {
                var chapters = _parsingService.GetChapters(bestChapterInfoForChapters, localWork.Series, localWork.SceneSource);

                if (chapters.Empty() && bestChapterInfoForChapters.IsPossibleSpecialChapter)
                {
                    var parsedSpecialChapterInfo = GetSpecialChapterInfo(localWork, bestChapterInfoForChapters);

                    if (parsedSpecialChapterInfo != null)
                    {
                        chapters = _parsingService.GetChapters(parsedSpecialChapterInfo, localWork.Series, localWork.SceneSource);
                    }
                }

                return chapters;
            }

            return new List<Chapter>();
        }

        private bool PreferOtherChapterInfo(ParsedWorkInfo fileChapterInfo, ParsedWorkInfo otherChapterInfo)
        {
            if (fileChapterInfo == null)
            {
                return true;
            }

            // When the files chapter info is not absolute prefer it over a parsed chapter info that is absolute
            if (!fileChapterInfo.IsAbsoluteNumbering && otherChapterInfo.IsAbsoluteNumbering)
            {
                return false;
            }

            return true;
        }
    }
}
