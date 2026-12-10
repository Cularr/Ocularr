using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    public class AggregateChapters : IAggregateLocalWork
    {
        public int Order => 1;

        private readonly IParsingService _parsingService;
        private readonly IEvidenceReader _evidenceReader;
        private readonly IDownloadTitleParser _downloadTitleParser;

        public AggregateChapters(IParsingService parsingService, IEvidenceReader evidenceReader, IDownloadTitleParser downloadTitleParser)
        {
            _parsingService = parsingService;
            _evidenceReader = evidenceReader;
            _downloadTitleParser = downloadTitleParser;
        }

        public LocalWork Aggregate(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            localWork.FallbackLanguage = localWork.DownloadClientChapterInfo?.FallbackLanguage ?? _downloadTitleParser.GetGrabbedLanguage(downloadClientItem);
            localWork.Works = _downloadTitleParser.PreferGrabbedWorks(downloadClientItem, localWork.Series, localWork.SeriesWorks, GetChapters(localWork, downloadClientItem));

            return localWork;
        }

        private ParsedWorkInfo GetBestChapterInfo(LocalWork localWork)
        {
            var parsedWorkInfo = localWork.FileChapterInfo;
            var downloadClientChapterInfo = localWork.DownloadClientChapterInfo;
            var folderChapterInfo = localWork.FolderChapterInfo;

            if (!localWork.OtherMediaFiles && !SceneChecker.IsSceneTitle(Path.GetFileNameWithoutExtension(localWork.Path)) && !localWork.Evidence.HasOverrides())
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

        private List<Work> GetChapters(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var bestChapterInfoForChapters = GetBestChapterInfo(localWork);
            var isMediaFile = MediaFileExtensions.Extensions.Contains(Path.GetExtension(localWork.Path));

            if (bestChapterInfoForChapters == null)
            {
                return new List<Work>();
            }

            if (ValidateParsedWorkInfo.ValidateForSeriesType(bestChapterInfoForChapters, localWork.Series, isMediaFile))
            {
                var evidence = localWork.Evidence ?? (bestChapterInfoForChapters.FullVolume && localWork.MediaInfo != null ? _evidenceReader.Read(localWork.Path) : null);
                bestChapterInfoForChapters.Isbns = evidence?.Isbns ?? new List<string>();
                bestChapterInfoForChapters.FallbackLanguage = GetFallbackLanguage(localWork) ?? localWork.FallbackLanguage;
                var chapters = _parsingService.GetWorks(bestChapterInfoForChapters, localWork.Series, localWork.SeriesWorks);

                if (chapters.Empty() && bestChapterInfoForChapters.IsPossibleSpecialChapter)
                {
                    var parsedSpecialChapterInfo = GetSpecialChapterInfo(localWork, bestChapterInfoForChapters);

                    if (parsedSpecialChapterInfo != null)
                    {
                        chapters = _parsingService.GetWorks(parsedSpecialChapterInfo, localWork.Series, localWork.SeriesWorks);
                    }
                }

                return chapters;
            }

            return new List<Work>();
        }

        private static Language GetFallbackLanguage(LocalWork localWork)
        {
            return (localWork.MediaInfo?.LanguageISO).ParseLanguageIso()
                .Concat(localWork.DownloadClientChapterInfo?.Languages ?? new List<Language>())
                .Concat(localWork.FolderChapterInfo?.Languages ?? new List<Language>())
                .Append(localWork.DownloadClientChapterInfo?.FallbackLanguage)
                .FirstOrDefault(l => l != null && l != Language.Unknown);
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
