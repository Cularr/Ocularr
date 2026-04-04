using System.IO;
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
            var extensionResult = IsSample(path, isSpecial);

            if (extensionResult != DetectSampleResult.Indeterminate)
            {
                return extensionResult;
            }

            var pageCount = _comicFileInfoReader.GetPageCount(path);

            if (!pageCount.HasValue)
            {
                _logger.Error("Failed to get page count from the file, make sure the file is a valid comic archive");
                return DetectSampleResult.Indeterminate;
            }

            var expectedPages = series.PagesPerChapter > 0 ? series.PagesPerChapter : 30;

            return IsSample(path, pageCount.Value, expectedPages);
        }

        public DetectSampleResult IsSample(LocalChapter localChapter)
        {
            var extensionResult = IsSample(localChapter.Path, localChapter.IsSpecial);

            if (extensionResult != DetectSampleResult.Indeterminate)
            {
                return extensionResult;
            }

            var expectedPages = 0;

            foreach (var chapter in localChapter.Chapters)
            {
                expectedPages += chapter.PageCount > 0 ? chapter.PageCount : localChapter.Series.PagesPerChapter;
            }

            if (localChapter.MediaInfo == null)
            {
                _logger.Error("Failed to get page count from the file, make sure the file is a valid comic archive");
                return DetectSampleResult.Indeterminate;
            }

            if (expectedPages == 0)
            {
                _logger.Debug("Series page count is 0, defaulting to 30 pages");
                expectedPages = 30;
            }

            return IsSample(localChapter.Path, localChapter.MediaInfo.PageCount, expectedPages);
        }

        private DetectSampleResult IsSample(string path, bool isSpecial)
        {
            if (isSpecial)
            {
                _logger.Debug("Special, skipping sample check");
                return DetectSampleResult.NotSample;
            }

            var extension = Path.GetExtension(path);

            if (extension != null && !MediaFileExtensions.Extensions.Contains(extension))
            {
                _logger.Debug("Skipping sample check for {0} file", extension);
                return DetectSampleResult.NotSample;
            }

            return DetectSampleResult.Indeterminate;
        }

        private DetectSampleResult IsSample(string path, int actualPages, int expectedPages)
        {
            var minimumPages = GetMinimumAllowedPageCount(expectedPages);

            if (actualPages == 0)
            {
                _logger.Error("[{0}] has a page count of 0, is it a valid comic file?", path);
                return DetectSampleResult.Sample;
            }

            if (actualPages < minimumPages)
            {
                _logger.Debug("[{0}] appears to be a sample. Pages: {1}. Expected at least: {2} pages", path, actualPages, minimumPages);
                return DetectSampleResult.Sample;
            }

            _logger.Debug("[{0}] does not appear to be a sample. {1} pages is more than minimum of {2} pages", path, actualPages, minimumPages);
            return DetectSampleResult.NotSample;
        }

        private int GetMinimumAllowedPageCount(int expectedPages)
        {
            // Very short chapters (2 pages or less) - minimum 1 page
            if (expectedPages <= 2)
            {
                return 1;
            }

            // Short chapters (10 pages or less) - minimum 3 pages
            if (expectedPages <= 10)
            {
                return 3;
            }

            // Standard chapters (30 pages or less) - minimum 8 pages
            if (expectedPages <= 30)
            {
                return 8;
            }

            // Longer chapters - minimum 20 pages
            return 20;
        }
    }
}
