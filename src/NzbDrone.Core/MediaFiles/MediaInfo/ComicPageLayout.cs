using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static class ComicPageLayout
    {
        public const int EdgeSamples = 64;

        private const int BusyEdgeSpread = 96;
        private const double ContinuousEdgeDifference = 12;
        private const int MinimumSeams = 2;
        private const int MinimumLooseSeams = 4;
        private const int StripPageRatio = 3;
        private const int TallPageRatio = 2;
        private const int MinimumHeightSamples = 4;
        private const double VaryingHeightSpread = 0.1;
        private const int MinimumHighTierQuality = 60;

        public static bool IsStripPage(int height, int width)
        {
            return IsTallerThan(height, width, StripPageRatio);
        }

        public static ResolutionTier GetTier(int height, int width, bool isWebtoon)
        {
            return isWebtoon || IsStripPage(height, width) ? Quality.GetTierFromWidth(width) : Quality.GetTierFromHeight(height);
        }

        public static ResolutionTier CapTier(ResolutionTier tier, int? jpegQuality)
        {
            return jpegQuality < MinimumHighTierQuality && tier is ResolutionTier.HQ or ResolutionTier.UHQ ? ResolutionTier.MQ : tier;
        }

        public static bool IsWebtoon(IReadOnlyCollection<ComicPageSampleModel> pages)
        {
            if (pages.Count == 0)
            {
                return false;
            }

            if (pages.Count(p => IsTallerThan(p.Height, p.Width, TallPageRatio)) * 2 > pages.Count)
            {
                return true;
            }

            var (busy, continuous) = CountSeams(pages);

            return (busy >= MinimumSeams && continuous * 2 >= busy) || (busy >= MinimumLooseSeams && continuous * 4 >= busy) || HasVaryingHeights(pages);
        }

        private static bool IsTallerThan(int height, int width, int ratio)
        {
            return width > 0 && height > (long)width * ratio;
        }

        private static bool HasVaryingHeights(IReadOnlyCollection<ComicPageSampleModel> pages)
        {
            var story = pages.Where(p => !p.IsCover && p.Width > 0).ToList();

            if (story.Count < MinimumHeightSamples)
            {
                return false;
            }

            var width = story.Select(p => p.Width).OrderBy(w => w).ToList().Median();
            var ratios = story.Where(p => Math.Abs(p.Width - width) <= width / 50).Select(p => (double)p.Height / p.Width).OrderBy(r => r).ToList();

            if (ratios.Count < MinimumHeightSamples)
            {
                return false;
            }

            var spread = ratios.Percentile(3, 4) - ratios.Percentile(1, 4);

            return spread >= VaryingHeightSpread * ratios.Median();
        }

        private static SeamCounts CountSeams(IReadOnlyCollection<ComicPageSampleModel> pages)
        {
            var byIndex = pages.Where(p => !p.IsCover).GroupBy(p => p.PageIndex).ToDictionary(g => g.Key, g => g.First());
            var busy = 0;
            var continuous = 0;

            foreach (var upper in byIndex.Values)
            {
                if (!byIndex.TryGetValue(upper.PageIndex + 1, out var lower) ||
                    upper.BottomEdge == null ||
                    lower.TopEdge == null ||
                    Math.Abs(upper.Width - lower.Width) > upper.Width / 50)
                {
                    continue;
                }

                if (Spread(upper.BottomEdge) <= BusyEdgeSpread && Spread(lower.TopEdge) <= BusyEdgeSpread)
                {
                    continue;
                }

                busy++;

                if (Difference(upper.BottomEdge, lower.TopEdge) <= ContinuousEdgeDifference)
                {
                    continuous++;
                }
            }

            return new SeamCounts(busy, continuous);
        }

        private static int Spread(byte[] edge)
        {
            return edge.Max() - edge.Min();
        }

        private static double Difference(byte[] upper, byte[] lower)
        {
            return upper.Zip(lower, (a, b) => Math.Abs(a - b)).Average();
        }

        private sealed record SeamCounts(int Busy, int Continuous);
    }
}
