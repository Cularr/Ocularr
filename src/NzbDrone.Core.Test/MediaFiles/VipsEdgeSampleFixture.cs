using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [Category("MediaDecoder")]
    public class VipsEdgeSampleFixture : CoreTest<VipsImageService>
    {
        private const int CanvasWidth = 1890;
        private const int CanvasHeight = 1417;

        private static byte[] GivenPage(int pageLeft, int pageRight, byte background = 0)
        {
            var pixels = new byte[CanvasWidth * CanvasHeight * 3];

            for (var y = 0; y < CanvasHeight; y++)
            {
                for (var x = 0; x < CanvasWidth; x++)
                {
                    var inPage = x >= pageLeft && x < pageRight;
                    var art = inPage && y > 300 && y < 1100 && x > pageLeft + 100 && x < pageRight - 100;
                    var value = art ? (byte)40 : inPage ? (byte)245 : background;
                    var offset = ((y * CanvasWidth) + x) * 3;

                    pixels[offset] = value;
                    pixels[offset + 1] = value;
                    pixels[offset + 2] = value;
                }
            }

            return pixels.ToJpeg(CanvasWidth, CanvasHeight, quality: 85);
        }

        private ComicPageSampleModel Read(byte[] image, int pageIndex = 0)
        {
            using var stream = new MemoryStream(image);

            var page = Subject.ReadPage(stream);
            page.PageIndex = pageIndex;

            return page;
        }

        [Test]
        public void should_sample_edges_inside_dark_side_bars()
        {
            var page = Read(GivenPage(472, 1418));

            page.TopEdge.Should().OnlyContain(v => v > 200);
            page.BottomEdge.Should().OnlyContain(v => v > 200);
        }

        [Test]
        public void should_not_detect_portrait_pages_on_dark_canvas_as_webtoon()
        {
            var image = GivenPage(472, 1418);
            var pages = Enumerable.Range(0, 3).Select(i => Read(image, i)).ToList();

            ComicPageLayout.IsWebtoon(pages).Should().BeFalse();
        }

        [Test]
        public void should_sample_full_width_of_page_without_bars()
        {
            const int width = 1024;
            const int height = 1536;
            var pixels = new byte[width * height * 3];

            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = (byte)(((i / 3) % width) * 255 / (width - 1));
            }

            var page = Read(pixels.ToPng(width, height));
            var expected = Enumerable.Range(0, ComicPageLayout.EdgeSamples).Select(i => i * 4).ToList();

            page.TopEdge.Select((v, i) => v - expected[i]).Should().OnlyContain(d => d >= -3 && d <= 3);
            page.BottomEdge.Select((v, i) => v - expected[i]).Should().OnlyContain(d => d >= -3 && d <= 3);
        }

        [Test]
        public void should_keep_full_width_when_dark_area_is_only_on_one_side()
        {
            var page = Read(GivenPage(945, CanvasWidth));

            page.TopEdge.First().Should().BeLessThan(50);
            page.TopEdge.Last().Should().BeGreaterThan(200);
        }

        [Test]
        public void should_keep_full_width_for_light_margins()
        {
            var page = Read(GivenPage(472, 1418, 160));

            page.TopEdge.First().Should().BeInRange(140, 180);
            page.TopEdge.Last().Should().BeInRange(140, 180);
        }

        [Test]
        public void should_keep_full_width_for_dark_row_across_page()
        {
            var page = Read(GivenPage(0, 0));

            page.TopEdge.Should().HaveCount(ComicPageLayout.EdgeSamples).And.OnlyContain(v => v < 50);
        }
    }
}
