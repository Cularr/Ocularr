using System.Linq;
using NLog;
using NzbDrone.Common.Instrumentation;

namespace NzbDrone.Core.Qualities
{
    public static class QualityFinder
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(QualityFinder));

        public static Quality FindBySourceAndResolution(QualitySource source, ResolutionTier tier)
        {
            var matchingQuality = Quality.All.SingleOrDefault(q => q.Source == source && q.Tier == tier);

            if (matchingQuality != null)
            {
                return matchingQuality;
            }

            if (tier == ResolutionTier.Vector)
            {
                return source == QualitySource.Master ? Quality.MasterVector : Quality.DigitalVector;
            }

            // Handle releases that have a lower tier source, so they don't get rolled up incorrectly
            if (tier < ResolutionTier.MQ)
            {
                switch (source)
                {
                    case QualitySource.Cam:
                        return Quality.CamLQ;
                    case QualitySource.WebRip:
                        return Quality.WebRipLQ;
                    case QualitySource.Scan:
                        return Quality.ScanLQ;
                    case QualitySource.Retail:
                        return Quality.RetailLQ;
                    case QualitySource.Hybrid:
                        return Quality.HybridLQ;
                }
            }

            var matchingTier = Quality.All.Where(q => q.Tier == tier && q.Source != QualitySource.Cam)
                                          .OrderBy(q => q.Source)
                                          .ToList();

            var nearestQuality = Quality.Unknown;

            foreach (var quality in matchingTier)
            {
                if (quality.Source >= source)
                {
                    nearestQuality = quality;
                    break;
                }
            }

            Logger.Warn("Unable to find exact quality for {0} and {1}. Using {2} as fallback", source, tier, nearestQuality);

            return nearestQuality;
        }
    }
}
