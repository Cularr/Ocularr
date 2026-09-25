using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class DeletedChapterFileSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public DeletedChapterFileSpecification(IDiskProvider diskProvider, IConfigService configService, Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Disk;
        public RejectionType Type => RejectionType.Temporary;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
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

            var missingChapterFiles = subject.Chapters
                                             .Where(v => v.ChapterFileId != 0)
                                             .Select(v => v.ChapterFile.Value)
                                             .DistinctBy(v => v.Id)
                                             .Where(v => IsChapterFileMissing(subject.Series, v))
                                             .ToArray();

            if (missingChapterFiles.Any())
            {
                foreach (var missingChapterFile in missingChapterFiles)
                {
                    _logger.Trace("Chapter file {0} is missing from disk.", missingChapterFile.RelativePath);
                }

                _logger.Debug("Files for this chapter exist in the database but not on disk, will be unmonitored on next diskscan. skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.ChapterNotMonitored, "Chapter is not monitored");
            }

            return DownloadSpecDecision.Accept();
        }

        private bool IsChapterFileMissing(Series series, ChapterFile chapterFile)
        {
            var fullPath = Path.Combine(series.Path, chapterFile.RelativePath);

            return !_diskProvider.FileExists(fullPath);
        }
    }
}
