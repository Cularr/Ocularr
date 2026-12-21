using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class MatchesGrabSpecification : IImportDecisionEngineSpecification
    {
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MatchesGrabSpecification(IWorkService workService, Logger logger)
        {
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var releaseInfo = localWork.Release;

            if (releaseInfo == null || releaseInfo.WorkIds.Empty())
            {
                return ImportSpecDecision.Accept();
            }

            var seriesWorks = localWork.SeriesWorks ?? _workService.GetSeriesWorks(localWork.Series.Id);
            var expected = seriesWorks.GetCoveredIds(seriesWorks.Works.Where(w => releaseInfo.WorkIds.Contains(w.Id)));
            expected.UnionWith(releaseInfo.WorkIds);

            var unexpected = localWork.Works.Where(e => !seriesWorks.Covers(expected, e)).ToList();

            if (unexpected.Any())
            {
                _logger.Debug("Unexpected chapter(s) in file: {0}", FormatChapter(unexpected));

                if (unexpected.Count == 1)
                {
                    return ImportSpecDecision.Reject(ImportRejectionReason.ChapterNotFoundInRelease, "File parsed as chapter {0}, which was not part of the grabbed release: {1}", FormatChapter(unexpected), releaseInfo.Title);
                }

                return ImportSpecDecision.Reject(ImportRejectionReason.ChapterNotFoundInRelease, "File parsed as chapters {0}, which were not part of the grabbed release: {1}", FormatChapter(unexpected), releaseInfo.Title);
            }

            return ImportSpecDecision.Accept();
        }

        private string FormatChapter(List<Work> chapters)
        {
            return string.Join(", ", chapters.Select(e => $"{e.VolumeNumber}x{e.Number:00.##}"));
        }
    }
}
