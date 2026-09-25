using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class AcceptableSizeSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IChapterService _chapterService;
        private readonly Logger _logger;

        public AcceptableSizeSpecification(IChapterService chapterService, Logger logger)
        {
            _chapterService = chapterService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteChapter subject, ReleaseDecisionInformation information)
        {
            _logger.Debug("Beginning size check for: {0}", subject);

            var quality = subject.ParsedChapterInfo.Quality.Quality;

            if (subject.ParsedChapterInfo.Special)
            {
                _logger.Debug("Special release found, skipping size check.");
                return DownloadSpecDecision.Accept();
            }

            if (subject.Release.Size == 0)
            {
                _logger.Debug("Release has unknown size, skipping size check");
                return DownloadSpecDecision.Accept();
            }

            var seriesPageCount = subject.Series.PagesPerChapter;
            var totalPages = 0;

            if (seriesPageCount == 0)
            {
                _logger.Debug("Series average pages per chapter is not set, defaulting to 30 pages per chapter");
                seriesPageCount = 30;
            }

            // For each chapter use the page count of the chapter or fallback to the series average page count
            foreach (var chapter in subject.Chapters)
            {
                totalPages += chapter.PageCount > 0 ? chapter.PageCount : seriesPageCount;
            }

            // Reject if the page count is 0
            if (totalPages == 0)
            {
                _logger.Debug("Page count of all chapters is 0, unable to validate size until it is available, rejecting");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.UnknownRuntime, "Page count of all chapters is 0, unable to validate size until it is available");
            }

            var qualityProfile = subject.Series.QualityProfile.Value;
            var qualityIndex = qualityProfile.GetIndex(quality, true);
            var qualityOrGroup = qualityProfile.Items[qualityIndex.Index];
            var item = qualityOrGroup.Quality == null ? qualityOrGroup.Items[qualityIndex.GroupIndex] : qualityOrGroup;

            if (item.MinSize.HasValue)
            {
                var minSize = item.MinSize.Value.Megabytes();

                // Multiply minSize by total pages of all chapters
                minSize *= totalPages;

                // If the parsed size is smaller than minSize we don't want it
                if (subject.Release.Size < minSize)
                {
                    var pagesMessage = subject.Chapters.Count == 1 ? $"{totalPages} pages" : $"{subject.Chapters.Count} chapters totalling {totalPages} pages";

                    _logger.Debug("Item: {0}, Size: {1} is smaller than minimum allowed size ({2} bytes for {3}), rejecting.", subject, subject.Release.Size, minSize, pagesMessage);
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.BelowMinimumSize, "{0} is smaller than minimum allowed {1} (for {2})", subject.Release.Size.SizeSuffix(), minSize.SizeSuffix(), pagesMessage);
                }
            }

            if (!item.MaxSize.HasValue || item.MaxSize.Value == 0)
            {
                _logger.Debug("Max size is unlimited, skipping size check");
            }
            else
            {
                var maxSize = item.MaxSize.Value.Megabytes();

                // Multiply maxSize by total pages of all chapters
                maxSize *= totalPages;

                // If the parsed size is greater than maxSize we don't want it
                if (subject.Release.Size > maxSize)
                {
                    var pagesMessage = subject.Chapters.Count == 1 ? $"{totalPages} pages" : $"{subject.Chapters.Count} chapters totalling {totalPages} pages";

                    _logger.Debug("Item: {0}, Size: {1} is greater than maximum allowed size ({2} for {3}), rejecting", subject, subject.Release.Size, maxSize, pagesMessage);
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.AboveMaximumSize, "{0} is larger than maximum allowed {1} (for {2})", subject.Release.Size.SizeSuffix(), maxSize.SizeSuffix(), pagesMessage);
                }
            }

            _logger.Debug("Item: {0}, meets size constraints", subject);
            return DownloadSpecDecision.Accept();
        }
    }
}
