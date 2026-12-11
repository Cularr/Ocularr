using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class NoPageLossSpecification : IImportDecisionEngineSpecification
    {
        private const double PageTolerance = 0.1;

        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public NoPageLossSpecification(IWorkService workService, Logger logger)
        {
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var newPages = localWork.MediaInfo?.PageCount ?? 0;

            if (newPages == 0 || localWork.MediaInfo.IsWebtoon)
            {
                return ImportSpecDecision.Accept();
            }

            var upstreamPages = localWork.Works.Any() && localWork.Works.All(w => w.PageCount > 0) ? localWork.Works.Sum(w => w.PageCount.Value) : 0;

            if (upstreamPages > 0 && newPages >= upstreamPages * (1 - PageTolerance))
            {
                return ImportSpecDecision.Accept();
            }

            var coverage = _workService.GetCoverage(localWork.Works).ExceptOtherChapterParts(localWork.ChapterPartInfo?.ChapterPartNumber);
            var existing = coverage.AllFiles;

            if (existing.Empty() || coverage.BlockingFiles.Any() || coverage.Units.Any(HasAmbiguousFiles) || existing.Any(f => (f.MediaInfo?.PageCount ?? 0) == 0 || f.MediaInfo.IsWebtoon))
            {
                return ImportSpecDecision.Accept();
            }

            var existingPages = existing.Sum(f => f.MediaInfo.PageCount);

            if (newPages >= existingPages * (1 - PageTolerance))
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("{0} has {1} pages, existing files have {2}. Skipping", localWork.Path, newPages, existingPages);

            return ImportSpecDecision.Reject(ImportRejectionReason.FewerPages, "Has fewer pages than the existing files ({0} instead of {1})", newPages, existingPages);
        }

        private static bool HasAmbiguousFiles(CoveredWork unit)
        {
            var otherFiles = unit.Files.Count(f => !unit.PartFiles.Contains(f));

            return unit.Files.Count == 0 || unit.HasOverlappingPartFiles || otherFiles > 1 || (otherFiles == 1 && unit.PartFiles.Any());
        }
    }
}
