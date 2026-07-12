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
        [TestCase(1280, 800, true, ResolutionTier.MQ)]
        [TestCase(1140, 700, true, ResolutionTier.LQ)]
        [TestCase(9151, 1200, false, ResolutionTier.HQ)]
        [TestCase(9000, 720, false, ResolutionTier.LQ)]
        public void should_get_tier_from_page_layout(int height, int width, bool isWebtoon, ResolutionTier expected)
        {
            ComicPageLayout.GetTier(height, width, isWebtoon).Should().Be(expected);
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

        private static ComicPageSampleModel Page(int index, byte[] top, byte[] bottom, int width = 800)
        {
            return new ComicPageSampleModel { PageIndex = index, Width = width, Height = 1200, TopEdge = top, BottomEdge = bottom };
        }
    }
}
