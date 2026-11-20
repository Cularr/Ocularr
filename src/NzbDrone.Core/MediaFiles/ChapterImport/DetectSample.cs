using System;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IDetectSample
    {
        DetectSampleResult IsSample(Series series, string path, bool isSpecial);
        DetectSampleResult IsSample(LocalWork localWork);
    }

    // Sample detection for comic chapters, uses page count thresholds
    // When page count is 0 or unavailable, import is NOT blocked (permissive for sparse metadata)
    public class DetectSample : IDetectSample
    {
        private const double PageAspectRatio = 1.42;

        private readonly IComicFileInfoReader _comicFileInfoReader;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public DetectSample(IComicFileInfoReader comicFileInfoReader, IWorkService workService, Logger logger)
        {
            _comicFileInfoReader = comicFileInfoReader;
            _workService = workService;
            _logger = logger;
        }

        public DetectSampleResult IsSample(Series series, string path, bool isSpecial)
        {
            var extensionResult = IsSample(path, isSpecial);

            if (extensionResult != DetectSampleResult.Indeterminate)
            {
                return extensionResult;
            }

            var mediaInfo = _comicFileInfoReader.GetComicInfo(path);

            if (mediaInfo == null)
            {
                _logger.Error("Failed to get page count from the file, make sure the file is a valid comic archive");
                return DetectSampleResult.Indeterminate;
            }

            var expectedPages = series.PagesPerChapter > 0 ? series.PagesPerChapter : SeriesWorks.DefaultPagesPerChapter;

            return IsSample(path, GetEquivalentPageCount(mediaInfo), expectedPages);
        }

        public DetectSampleResult IsSample(LocalWork localWork)
        {
            if (localWork.SplitChapterInfo?.IsSplitChapter == true)
            {
                _logger.Debug("Split chapter part, skipping sample check");
                return DetectSampleResult.NotSample;
            }

            var extensionResult = IsSample(localWork.Path, localWork.IsSpecial || (localWork.FileChapterInfo?.NumberedSpecial ?? false));

            if (extensionResult != DetectSampleResult.Indeterminate)
            {
                return extensionResult;
            }

            if (localWork.MediaInfo == null)
            {
                _logger.Error("Failed to get page count from the file, make sure the file is a valid comic archive");
                return DetectSampleResult.Indeterminate;
            }

            var expectedPages = localWork.Works.Any()
                ? _workService.GetSeriesWorks(localWork.Series.Id).GetExpectedPageCount(localWork.Works, localWork.Series.PagesPerChapter)
                : SeriesWorks.DefaultPagesPerChapter;

            return IsSample(localWork.Path, GetEquivalentPageCount(localWork.MediaInfo), expectedPages);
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

        private static int GetEquivalentPageCount(ComicMediaInfoModel mediaInfo)
        {
            if (!mediaInfo.IsWebtoon || mediaInfo.ImageWidth <= 0 || mediaInfo.ImageHeight <= 0)
            {
                return mediaInfo.PageCount;
            }

            var pagesPerImage = mediaInfo.ImageHeight / (mediaInfo.ImageWidth * PageAspectRatio);

            return pagesPerImage > 1 ? (int)Math.Round(mediaInfo.PageCount * pagesPerImage) : mediaInfo.PageCount;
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
