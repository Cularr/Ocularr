using System.Linq;
using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class MatchesComicInfoSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MatchesComicInfoSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var fileInfo = localWork.FileChapterInfo;

            if (fileInfo == null || !Parser.Parser.TryParseTagNumber(localWork.MediaInfo?.Number, out var tagNumber))
            {
                _logger.Debug("No file ParsedWorkInfo or ComicInfo number, skipping check");
                return ImportSpecDecision.Accept();
            }

            var fileNumbers = fileInfo.AbsoluteChapterNumbers.Concat(fileInfo.ChapterNumbers ?? []).ToList();

            if (fileNumbers.Count == 0)
            {
                _logger.Debug("No chapter numbers in file name, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (fileInfo.IsSplitChapter && fileInfo.SplitPart is >= 1 and <= 9)
            {
                fileNumbers.AddRange(fileNumbers.Select(n => n + (fileInfo.SplitPart.Value / 10m)).ToList());
            }

            if (fileNumbers.Contains(tagNumber))
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("Number {0} in ComicInfo doesn't match {1} in the file name", localWork.MediaInfo.Number, string.Join(", ", fileNumbers));

            return ImportSpecDecision.Reject(ImportRejectionReason.ChapterUnexpected, "Number {0} in ComicInfo doesn't match {1} in the file name", localWork.MediaInfo.Number, string.Join(", ", fileNumbers));
        }
    }
}
