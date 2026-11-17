using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class DeletedWorkFileSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IWorkService _workService;
        private readonly ISeriesService _seriesService;
        private readonly Logger _logger;

        public DeletedWorkFileSpecification(IDiskProvider diskProvider, IConfigService configService, IWorkService workService, ISeriesService seriesService, Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _workService = workService;
            _seriesService = seriesService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Disk;
        public RejectionType Type => RejectionType.Temporary;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteWork subject, ReleaseDecisionInformation information)
        {
            if (!_configService.AutoUnmonitorPreviouslyDownloadedChapters)
            {
                return DownloadSpecDecision.Accept();
            }

            if (information.SearchCriteria != null)
            {
                _logger.Debug("Skipping deleted chapterfile check during search");
                return DownloadSpecDecision.Accept();
            }

            var missingWorkFiles = _workService.GetCoverage(subject).AllFiles
                                             .DistinctBy(v => v.Id)
                                             .Where(v => IsWorkFileMissing(subject.Series, v))
                                             .ToArray();

            if (missingWorkFiles.Any())
            {
                foreach (var missingWorkFile in missingWorkFiles)
                {
                    _logger.Trace("Chapter file {0} is missing from disk.", missingWorkFile.RelativePath);
                }

                _logger.Debug("Files for this chapter exist in the database but not on disk, will be unmonitored on next diskscan. skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.ChapterNotMonitored, "Chapter is not monitored");
            }

            return DownloadSpecDecision.Accept();
        }

        private bool IsWorkFileMissing(Series series, WorkFile workFile)
        {
            var seriesPath = workFile.SeriesId == series.Id ? series.Path : _seriesService.GetSeries(workFile.SeriesId).Path;
            var fullPath = Path.Combine(seriesPath, workFile.RelativePath);

            return !_diskProvider.FileExists(fullPath);
        }
    }
}
