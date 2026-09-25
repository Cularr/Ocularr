using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class MatchesGrabSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MatchesGrabSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (localChapter.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var releaseInfo = localChapter.Release;

            if (releaseInfo == null || releaseInfo.ChapterIds.Empty())
            {
                return ImportSpecDecision.Accept();
            }

            var unexpected = localChapter.Chapters.Where(e => releaseInfo.ChapterIds.All(o => o != e.Id)).ToList();

            if (unexpected.Any())
            {
                _logger.Debug("Unexpected chapter(s) in file: {0}", FormatChapter(unexpected));

                if (unexpected.Count == 1)
                {
                    return ImportSpecDecision.Reject(ImportRejectionReason.ChapterNotFoundInRelease, "Chapter {0} was not found in the grabbed release: {1}", FormatChapter(unexpected), releaseInfo.Title);
                }

                return ImportSpecDecision.Reject(ImportRejectionReason.ChapterNotFoundInRelease, "Chapters {0} were not found in the grabbed release: {1}", FormatChapter(unexpected), releaseInfo.Title);
            }

            return ImportSpecDecision.Accept();
        }

        private string FormatChapter(List<Chapter> chapters)
        {
            return string.Join(", ", chapters.Select(e => $"{e.VolumeNumber}x{e.ChapterNumber:00}"));
        }
    }
}
