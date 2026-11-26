using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaInfo
{
    [TestFixture]
    public class ComicPageLayoutFixture : TestBase
    {
        private static readonly byte[] Busy = Enumerable.Range(0, ComicPageLayout.EdgeSamples).Select(i => (byte)(i * 4)).ToArray();
        private static readonly byte[] Reversed = Busy.Reverse().ToArray();
        private static readonly byte[] White = Enumerable.Repeat((byte)255, ComicPageLayout.EdgeSamples).ToArray();

        [TestCase(2250, 1500, false, ResolutionTier.HQ)]
        [TestCase(2100, 1400, false, ResolutionTier.HQ)]
        [TestCase(1600, 1067, false, ResolutionTier.MQ)]
        [TestCase(1280, 800, true, ResolutionTier.LQ)]
        [TestCase(1140, 700, true, ResolutionTier.LQ)]
        [TestCase(9151, 1200, false, ResolutionTier.MQ)]
        [TestCase(9000, 720, false, ResolutionTier.LQ)]
        [TestCase(1600, 559, true, ResolutionTier.ELQ)]
        [TestCase(1600, 560, true, ResolutionTier.LQ)]
        [TestCase(2800, 969, true, ResolutionTier.LQ)]
        [TestCase(2800, 970, true, ResolutionTier.MQ)]
        [TestCase(3600, 1249, true, ResolutionTier.MQ)]
        [TestCase(3600, 1250, true, ResolutionTier.HQ)]
        [TestCase(6400, 2219, true, ResolutionTier.HQ)]
        [TestCase(6400, 2220, true, ResolutionTier.UHQ)]
        [TestCase(12000, 4320, true, ResolutionTier.UHQ)]
        [TestCase(12000, 4321, true, ResolutionTier.Unknown)]
        public void should_get_tier_from_page_layout(int height, int width, bool isWebtoon, ResolutionTier expected)
        {
            ComicPageLayout.GetTier(height, width, isWebtoon).Should().Be(expected);
        }

        [TestCase(ResolutionTier.HQ, 40, ResolutionTier.MQ)]
        [TestCase(ResolutionTier.UHQ, 59, ResolutionTier.MQ)]
        [TestCase(ResolutionTier.HQ, 60, ResolutionTier.HQ)]
        [TestCase(ResolutionTier.UHQ, 75, ResolutionTier.UHQ)]
        [TestCase(ResolutionTier.HQ, null, ResolutionTier.HQ)]
        [TestCase(ResolutionTier.MQ, 40, ResolutionTier.MQ)]
        [TestCase(ResolutionTier.LQ, 40, ResolutionTier.LQ)]
        [TestCase(ResolutionTier.Vector, 40, ResolutionTier.Vector)]
        public void should_cap_tier_of_heavily_compressed_pages(ResolutionTier tier, int? quality, ResolutionTier expected)
        {
            ComicPageLayout.CapTier(tier, quality).Should().Be(expected);
        }

        [Test]
        public void should_detect_webtoon_when_a_quarter_of_busy_seams_continue()
        {
            var pages = new[]
            {
                Page(1, null, Busy),
                Page(2, Busy, Reversed),
                Page(3, Busy, Reversed),
                Page(4, Busy, Reversed),
                Page(5, Busy, null)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeTrue();
        }

        [Test]
        public void should_not_detect_webtoon_when_fewer_than_a_quarter_of_busy_seams_continue()
        {
            var pages = new[]
            {
                Page(1, null, Busy),
                Page(2, Busy, Reversed),
                Page(3, Busy, Reversed),
                Page(4, Busy, Reversed),
                Page(5, Busy, Reversed),
                Page(6, Busy, null)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [Test]
        public void should_detect_webtoon_from_varying_heights_at_one_width()
        {
            var pages = new[]
            {
                Page(1, White, White, 800, 800),
                Page(2, White, White, 800, 960),
                Page(3, White, White, 800, 1120),
                Page(4, White, White, 800, 1280)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeTrue();
        }

        [Test]
        public void should_compare_heights_of_pages_within_two_percent_of_the_width()
        {
            var pages = new[]
            {
                Page(1, White, White, 784, 784),
                Page(2, White, White, 800, 960),
                Page(3, White, White, 800, 1120),
                Page(4, White, White, 816, 1306)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeTrue();
        }

        [Test]
        public void should_not_detect_webtoon_from_constant_page_heights()
        {
            var pages = Enumerable.Range(1, 8).Select(i => Page(i, White, White, 800, i == 4 ? 1160 : 1132)).ToArray();

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [Test]
        public void should_only_compare_heights_of_pages_with_the_same_width()
        {
            var pages = new[]
            {
                Page(1, White, White, 800, 800),
                Page(2, White, White, 1000, 1200),
                Page(3, White, White, 1200, 1680),
                Page(4, White, White, 1400, 2240)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [Test]
        public void should_need_four_pages_of_one_width_for_varying_heights()
        {
            var cover = Page(0, White, White, 800, 1120);
            cover.IsCover = true;
            var pages = new[]
            {
                cover,
                Page(1, White, White, 800, 800),
                Page(2, White, White, 800, 1040),
                Page(3, White, White, 800, 1280)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [Test]
        public void should_detect_webtoon_from_continuous_seams()
        {
            var pages = new[]
            {
                Page(1, null, Busy),
                Page(2, Busy, White),
                Page(10, White, Busy),
                Page(11, Busy, White),
                Page(20, White, Busy),
                Page(21, Reversed, White)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeTrue();
        }

        [Test]
        public void should_not_detect_webtoon_when_seams_break()
        {
            var pages = new[]
            {
                Page(1, null, Busy),
                Page(2, Reversed, Busy),
                Page(10, White, Busy),
                Page(11, Reversed, White),
                Page(20, White, Busy),
                Page(21, Busy, White)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [Test]
        public void should_ignore_blank_seams()
        {
            var pages = new[]
            {
                Page(1, null, White),
                Page(2, White, White),
                Page(3, White, White),
                Page(4, White, White)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [Test]
        public void should_not_join_pages_of_different_width()
        {
            var pages = new[]
            {
                Page(1, null, Busy),
                Page(2, Busy, Busy, 2000),
                Page(3, Busy, Busy),
                Page(4, Busy, null, 2000)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [TestCase(1800, 1800, 1800, 1800, true)]
        [TestCase(1680, 1680, 1680, 1680, true)]
        [TestCase(1584, 1608, 1616, 1624, true)]
        [TestCase(1760, 2080, 1900, 1136, true)]
        [TestCase(1136, 1136, 1136, 1632, false)]
        public void should_detect_webtoon_from_pages_over_two_widths(int first, int second, int third, int fourth, bool expected)
        {
            var pages = new[]
            {
                Page(1, White, White, 800, first),
                Page(2, White, White, 800, second),
                Page(3, White, White, 800, third),
                Page(4, White, White, 800, fourth)
            };

            ComicPageLayout.IsWebtoon(pages).Should().Be(expected);
        }

        [Test]
        public void should_not_detect_webtoon_when_only_half_of_the_pages_are_over_two_widths()
        {
            var pages = new[]
            {
                Page(1, White, White, 800, 1800),
                Page(2, White, White, 800, 1800),
                Page(3, White, White, 1000, 1420),
                Page(4, White, White, 1000, 1420)
            };

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        private static ComicPageSampleModel Page(int index, byte[] top, byte[] bottom, int width = 800, int height = 1200)
        {
            return new ComicPageSampleModel { PageIndex = index, Width = width, Height = height, TopEdge = top, BottomEdge = bottom };
        }
    }
}
