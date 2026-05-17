using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class MatchesFolderSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly IParsingService _parsingService;

        public MatchesFolderSpecification(IParsingService parsingService, Logger logger)
        {
            _logger = logger;
            _parsingService = parsingService;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var fileInfo = localWork.FileChapterInfo;
            var folderInfo = localWork.FolderChapterInfo;

            if (fileInfo != null && fileInfo.IsPossibleSceneVolumeSpecial)
            {
                fileInfo = _parsingService.ParseSpecialChapterTitle(fileInfo, fileInfo.ReleaseTitle, localWork.Series.BakaId);
            }

            if (folderInfo != null && folderInfo.IsPossibleSceneVolumeSpecial)
            {
                folderInfo = _parsingService.ParseSpecialChapterTitle(folderInfo, folderInfo.ReleaseTitle, localWork.Series.BakaId);
            }

            if (folderInfo == null)
            {
                _logger.Debug("No folder ParsedWorkInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (fileInfo == null)
            {
                _logger.Debug("No file ParsedWorkInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            var folderChapters = _parsingService.GetChapters(folderInfo, localWork.Series, true);
            var fileChapters = _parsingService.GetChapters(fileInfo, localWork.Series, true);

            if (folderChapters.Empty())
            {
                _logger.Debug("No chapter numbers in folder ParsedWorkInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            var unexpected = fileChapters.Where(e => folderChapters.All(o => o.Id != e.Id)).ToList();

            if (unexpected.Any())
            {
                _logger.Debug("Unexpected chapter(s) in file: {0}", FormatChapter(unexpected));

                if (unexpected.Count == 1)
                {
                    return ImportSpecDecision.Reject(ImportRejectionReason.ChapterUnexpected, "Chapter {0} was unexpected considering the {1} folder name", FormatChapter(unexpected), folderInfo.ReleaseTitle);
                }

                return ImportSpecDecision.Reject(ImportRejectionReason.ChapterUnexpected, "Chapters {0} were unexpected considering the {1} folder name", FormatChapter(unexpected), folderInfo.ReleaseTitle);
            }

            return ImportSpecDecision.Accept();
        }

        private string FormatChapter(List<Chapter> chapters)
        {
            return string.Join(", ", chapters.Select(e => $"{e.VolumeNumber}x{e.ChapterNumber:00}"));
        }
    }
}
