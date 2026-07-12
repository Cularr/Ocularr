using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static class ComicPageLayout
    {
        public const int EdgeSamples = 64;

        private const int BusyEdgeSpread = 96;
        private const double ContinuousEdgeDifference = 12;
        private const int MinimumSeams = 2;

        public static bool IsStripPage(int height, int width)
        {
            return width > 0 && height > width * 3;
        }

        public static ResolutionTier GetTier(int height, int width, bool isWebtoon)
        {
            return isWebtoon || IsStripPage(height, width) ? Quality.GetTierFromWidth(width) : Quality.GetTierFromHeight(height);
        }

        public static bool IsWebtoon(IReadOnlyCollection<ComicPageSampleModel> pages)
        {
            if (pages.Count == 0)
            {
                return false;
            }

            if (pages.Count(p => IsStripPage(p.Height, p.Width)) * 2 > pages.Count)
            {
                return true;
            }

            var (busy, continuous) = CountSeams(pages);

            return busy >= MinimumSeams && continuous * 2 >= busy;
        }

        public static bool NeedsMoreSeams(IReadOnlyCollection<ComicPageSampleModel> pages)
        {
            return pages.Any(p => p.TopEdge != null) && CountSeams(pages).Busy < MinimumSeams;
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
