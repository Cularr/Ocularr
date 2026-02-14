using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IDetectSample
    {
        DetectSampleResult IsSample(Series series, string path, bool isSpecial);
        DetectSampleResult IsSample(LocalChapter localChapter);
    }

    // Sample detection for comic chapters, uses page count thresholds
    // When page count is 0 or unavailable, import is NOT blocked (permissive for sparse metadata)
    public class DetectSample : IDetectSample
    {
        private readonly IComicFileInfoReader _comicFileInfoReader;
        private readonly Logger _logger;

        public DetectSample(IComicFileInfoReader comicFileInfoReader, Logger logger)
        {
            _comicFileInfoReader = comicFileInfoReader;
            _logger = logger;
        }

        public DetectSampleResult IsSample(Series series, string path, bool isSpecial)
        {
            if (isSpecial)
            {
                _logger.Debug("Special, skipping sample check");
                return DetectSampleResult.NotSample;
            }

            var pageCount = _comicFileInfoReader.GetPageCount(path);

            if (pageCount == 0)
            {
                _logger.Debug("Could not determine page count for '{0}', skipping sample check", path);
                return DetectSampleResult.NotSample;
            }

            var expectedPages = series.PagesPerChapter > 0 ? series.PagesPerChapter : 24;

            return IsSample(path, pageCount, expectedPages);
        }

        public DetectSampleResult IsSample(LocalChapter localChapter)
        {
            if (localChapter.IsSpecial)
            {
                _logger.Debug("Special, skipping sample check");
                return DetectSampleResult.NotSample;
            }

            // If no media info available, don't block import
            if (localChapter.MediaInfo == null)
            {
                _logger.Debug("No media info available for '{0}', skipping sample check", localChapter.Path);
                return DetectSampleResult.NotSample;
            }

            var actualPages = localChapter.MediaInfo.PageCount;

            // If page count is 0, don't block import
            if (actualPages == 0)
            {
                _logger.Debug("Page count is 0 for '{0}', skipping sample check", localChapter.Path);
                return DetectSampleResult.NotSample;
            }

            // Calculate expected pages from chapters
            var expectedPages = 0;
            foreach (var chapter in localChapter.Chapters)
            {
                expectedPages += chapter.PageCount > 0 ? chapter.PageCount : localChapter.Series.PagesPerChapter;
            }

            if (expectedPages == 0)
            {
                _logger.Debug("Expected page count is 0, defaulting to 24 pages");
                expectedPages = 24;
            }

            return IsSample(localChapter.Path, actualPages, expectedPages);
        }

        private DetectSampleResult IsSample(string path, int actualPages, int expectedPages)
        {
            var minimumPages = GetMinimumAllowedPageCount(expectedPages);

            if (actualPages < minimumPages)
            {
                _logger.Debug("[{0}] appears to be a sample. Pages: {1}. Expected at least: {2} pages", path, actualPages, minimumPages);
                return DetectSampleResult.Sample;
            }

            _logger.Debug("[{0}] does not appear to be a sample. {1} pages is more than minimum of {2} pages", path, actualPages, minimumPages);
            return DetectSampleResult.NotSample;
        }

        // When expected pages is 0, we default to 24 earlier, so this method always receives > 0
        // Thresholds: ≤10 pages → min 3; ≤24 pages → min 8; >24 pages → min 30%
        private int GetMinimumAllowedPageCount(int expectedPages)
        {
            // Very short chapters (10 pages or less) - minimum 3 pages
            if (expectedPages <= 10)
            {
                return 3;
            }

            // Standard chapters (24 pages or less) - minimum 8 pages
            if (expectedPages <= 24)
            {
                return 8;
            }

            // Longer chapters - minimum 30% of expected (floor)
            return (int)(expectedPages * 0.30);
        }
    }
}
