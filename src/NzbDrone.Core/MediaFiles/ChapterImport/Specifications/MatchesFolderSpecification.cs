using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class MatchesFolderSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly IParsingService _parsingService;
        private readonly IWorkService _workService;

        public MatchesFolderSpecification(IParsingService parsingService, IWorkService workService, Logger logger)
        {
            _logger = logger;
            _parsingService = parsingService;
            _workService = workService;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            if (localWork.Evidence.HasOverrides())
            {
                _logger.Debug("Numbers set by a metadata consumer, skipping folder check");
                return ImportSpecDecision.Accept();
            }

            var fileInfo = localWork.FileChapterInfo;
            var folderInfo = localWork.FolderChapterInfo;

            if (fileInfo != null && fileInfo.IsPossibleSceneVolumeSpecial)
            {
                fileInfo = _parsingService.ParseSpecialChapterTitle(fileInfo, fileInfo.ReleaseTitle, localWork.Series.ForeignSeriesId);
            }

            if (folderInfo != null && folderInfo.IsPossibleSceneVolumeSpecial)
            {
                folderInfo = _parsingService.ParseSpecialChapterTitle(folderInfo, folderInfo.ReleaseTitle, localWork.Series.ForeignSeriesId);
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

            var folderChapters = _parsingService.GetWorks(folderInfo.WithEditionEvidenceOf(fileInfo), localWork.Series, localWork.SeriesWorks);
            var fileChapters = _parsingService.GetWorks(fileInfo, localWork.Series, localWork.SeriesWorks);

            if (folderChapters.Empty())
            {
                _logger.Debug("No chapter numbers in folder ParsedWorkInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            var seriesWorks = localWork.SeriesWorks ?? _workService.GetSeriesWorks(localWork.Series.Id);
            var expected = seriesWorks.GetCoveredIds(folderChapters);

            var unexpected = seriesWorks.PreferWorks(fileChapters, folderChapters.Select(w => w.Id).ToHashSet()).Where(e => !seriesWorks.Covers(expected, e)).ToList();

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

        private string FormatChapter(List<Work> chapters)
        {
            return string.Join(", ", chapters.Select(e => $"{e.VolumeNumber}x{e.Number:00.##}"));
        }
    }
}
