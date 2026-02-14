using System.Collections.Generic;
using System.IO;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateChapters : IAggregateLocalChapter
    {
        public int Order => 1;

        private readonly IParsingService _parsingService;

        public AggregateChapters(IParsingService parsingService)
        {
            _parsingService = parsingService;
        }

        public LocalChapter Aggregate(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            localChapter.Chapters = GetChapters(localChapter);

            return localChapter;
        }

        private ParsedChapterInfo GetBestChapterInfo(LocalChapter localChapter)
        {
            var parsedChapterInfo = localChapter.FileChapterInfo;
            var downloadClientChapterInfo = localChapter.DownloadClientChapterInfo;
            var folderChapterInfo = localChapter.FolderChapterInfo;

            if (!localChapter.OtherMediaFiles && !SceneChecker.IsSceneTitle(Path.GetFileNameWithoutExtension(localChapter.Path)))
            {
                if (downloadClientChapterInfo != null &&
                    !downloadClientChapterInfo.FullVolume &&
                    PreferOtherChapterInfo(parsedChapterInfo, downloadClientChapterInfo))
                {
                    parsedChapterInfo = localChapter.DownloadClientChapterInfo;
                }
                else if (folderChapterInfo != null &&
                         !folderChapterInfo.FullVolume &&
                         PreferOtherChapterInfo(parsedChapterInfo, folderChapterInfo))
                {
                    parsedChapterInfo = localChapter.FolderChapterInfo;
                }
            }

            if (parsedChapterInfo == null)
            {
                parsedChapterInfo = GetSpecialChapterInfo(localChapter, parsedChapterInfo);
            }

            return parsedChapterInfo;
        }

        private ParsedChapterInfo GetSpecialChapterInfo(LocalChapter localChapter, ParsedChapterInfo parsedChapterInfo)
        {
            var title = Path.GetFileNameWithoutExtension(localChapter.Path);
            var specialChapterInfo = _parsingService.ParseSpecialChapterTitle(parsedChapterInfo, title, localChapter.Series);

            return specialChapterInfo;
        }

        private List<Chapter> GetChapters(LocalChapter localChapter)
        {
            var bestChapterInfoForChapters = GetBestChapterInfo(localChapter);
            var isMediaFile = MediaFileExtensions.Extensions.Contains(Path.GetExtension(localChapter.Path));

            if (bestChapterInfoForChapters == null)
            {
                return new List<Chapter>();
            }

            if (ValidateParsedChapterInfo.ValidateForSeriesType(bestChapterInfoForChapters, localChapter.Series, isMediaFile))
            {
                var chapters = _parsingService.GetChapters(bestChapterInfoForChapters, localChapter.Series, localChapter.SceneSource);

                if (chapters.Empty() && bestChapterInfoForChapters.IsPossibleSpecialChapter)
                {
                    var parsedSpecialChapterInfo = GetSpecialChapterInfo(localChapter, bestChapterInfoForChapters);

                    if (parsedSpecialChapterInfo != null)
                    {
                        chapters = _parsingService.GetChapters(parsedSpecialChapterInfo, localChapter.Series, localChapter.SceneSource);
                    }
                }

                return chapters;
            }

            return new List<Chapter>();
        }

        private bool PreferOtherChapterInfo(ParsedChapterInfo fileChapterInfo, ParsedChapterInfo otherChapterInfo)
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
