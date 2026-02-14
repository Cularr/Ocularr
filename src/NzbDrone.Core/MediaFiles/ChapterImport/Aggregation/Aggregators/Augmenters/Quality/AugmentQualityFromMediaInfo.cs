using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality
{
    public class AugmentQualityFromMediaInfo : IAugmentQuality
    {
        private readonly Logger _logger;

        public int Order => 4;
        public string Name => "MediaInfo";

        public AugmentQualityFromMediaInfo(Logger logger)
        {
            _logger = logger;
        }

        public AugmentQualityResult AugmentQuality(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (localChapter.MediaInfo == null)
            {
                return null;
            }

            var width = localChapter.MediaInfo.ImageWidth;
            var height = localChapter.MediaInfo.ImageHeight;
            var source = QualitySource.Unknown;
            var sourceConfidence = Confidence.Default;
            var title = localChapter.MediaInfo.Title?.Trim();

            if (title.IsNotNullOrWhiteSpace())
            {
                _logger.Debug("Parsing quality from media info title '{0}'", title);

                var parsedQuality = QualityParser.ParseQualityName(title);

                // Only use the quality if it's not unknown and the source is from the name (which is MediaInfo's title in this case)
                if (parsedQuality.Quality.Source != QualitySource.Unknown &&
                    parsedQuality.SourceDetectionSource == QualityDetectionSource.Name)
                {
                    source = parsedQuality.Quality.Source;
                    sourceConfidence = Confidence.MediaInfo;
                }
            }

            // TODO: ShouldMeasureAgainstHeight is currently a stub that always returns true.
            // Webtoons (height >> width, e.g., 800x12000) should measure against width.
            // Manga/Western comics (portrait, height > width) should measure against height.
            // This needs to be aspect-ratio aware and potentially series.Type aware.
            if (width > 0 && height > 0)
            {
                var series = localChapter.Series;
                var useHeight = Qualities.Quality.ShouldMeasureAgainstHeight(series, height, width);
                var tier = useHeight ? Qualities.Quality.GetTierFromHeight(height) : Qualities.Quality.GetTierFromWidth(width);

                _logger.Trace("Resolution {0}x{1} considered {2}", width, height, tier);
                return AugmentQualityResult.SourceAndResolutionOnly(source, sourceConfidence, tier, Confidence.MediaInfo);
            }

            _logger.Trace("Resolution {0}x{1}", width, height);

            return null;
        }
    }
}
