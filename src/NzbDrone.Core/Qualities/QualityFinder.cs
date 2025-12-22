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

            // Handle releases that have a Web source, so they don't get rolled up to Digital
            if (tier < ResolutionTier.HD)
            {
                switch (source)
                {
                    case QualitySource.WebRip:
                        return Quality.WebRipSD;
                    case QualitySource.Scan:
                        return Quality.ScanSD;
                    case QualitySource.Retail:
                        return Quality.RetailSD;
                    case QualitySource.Hybrid:
                        return Quality.HybridSD;
                }
            }

            var matchingTier = Quality.All.Where(q => q.Tier == tier)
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
