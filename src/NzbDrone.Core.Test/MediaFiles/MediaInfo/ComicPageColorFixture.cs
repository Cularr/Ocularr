using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaInfo
{
    [TestFixture]
    public class ComicPageColorFixture : TestBase
    {
        private const int Width = 256;
        private const int Height = 400;

        [Test]
        public void should_ignore_decoder_rounding_on_gray_page()
        {
            var random = new Random(1);
            var image = Page((x, y) =>
            {
                var shade = Art(x, y);

                return random.NextDouble() < 0.01 ? Rgba((byte)Math.Min(255, shade + 5), (byte)shade, (byte)shade) : Gray(shade);
            });

            ComicPageColor.Classify(image, Width, Height).Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_treat_browned_paper_ramp_as_grayscale()
        {
            var random = new Random(2);
            var image = Page((x, y) =>
            {
                var t = Art(x, y) / 255.0;

                return Rgba(Noise(random, 73 + (t * 170)), Noise(random, 72 + (t * 154)), Noise(random, 59 + (t * 155)));
            });

            ComicPageColor.Classify(image, Width, Height).Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_treat_faint_paper_cast_as_grayscale()
        {
            var image = Page((x, y) => x % 12 < 2 || y % 16 < 2 ? Gray(20) : Rgba(250, 246, 241));

            ComicPageColor.Classify(image, Width, Height).Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_detect_pastel_color_page()
        {
            var pastels = new[] { Rgba(240, 200, 210), Rgba(190, 215, 240), Rgba(245, 235, 190), Rgba(205, 180, 160) };
            var image = Page((x, y) =>
            {
                if (x % 32 < 2 || y % 40 < 2)
                {
                    return Gray(30);
                }

                var cell = ((x / 32) + (3 * (y / 40))) % 16;

                return cell < pastels.Length ? pastels[cell] : Gray(255);
            });

            ComicPageColor.Classify(image, Width, Height).Should().Be(ComicColorProfile.StandardRGB);
        }

        [TestCase(32, 16, ComicColorProfile.Grayscale)]
        [TestCase(64, 32, ComicColorProfile.Unknown)]
        [TestCase(128, 80, ComicColorProfile.StandardRGB)]
        public void should_classify_color_stamp_by_share(int stampWidth, int stampHeight, ComicColorProfile expected)
        {
            var image = Page((x, y) => x >= 64 && x < 64 + stampWidth && y >= 64 && y < 64 + stampHeight ? Rgba(200, 30, 40) : Gray(Art(x, y)));

            ComicPageColor.Classify(image, Width, Height).Should().Be(expected);
        }

        [TestCase(35, ComicColorProfile.Grayscale)]
        [TestCase(80, ComicColorProfile.StandardRGB)]
        public void should_treat_sepia_as_grayscale_up_to_saturation_cap(double saturation, ComicColorProfile expected)
        {
            var image = Page((x, y) => Chroma(110 + (70.0 * y / Height), -0.755 * saturation * x / Width, 0.656 * saturation * x / Width));

            ComicPageColor.Classify(image, Width, Height).Should().Be(expected);
        }

        [Test]
        public void should_detect_red_and_black_duotone()
        {
            var image = Page((x, y) =>
            {
                if (x % 16 < 2)
                {
                    return Gray(15);
                }

                return y % 50 < 8 ? Rgba(190, 25, 30) : Gray(250);
            });

            ComicPageColor.Classify(image, Width, Height).Should().Be(ComicColorProfile.StandardRGB);
        }

        [Test]
        public void should_ignore_transparent_pixels()
        {
            var image = Page((x, y) => x < 100 ? Rgba(255, 0, 0, 0) : Gray(Art(x, y)));

            ComicPageColor.Classify(image, Width, Height).Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_not_classify_fully_transparent_page()
        {
            var image = Page((x, y) => Rgba(255, 0, 0, 0));

            ComicPageColor.Classify(image, Width, Height).Should().Be(ComicColorProfile.Unknown);
        }

        [TestCase(0, 0, 0, ComicColorProfile.Unknown)]
        [TestCase(10, 0, 0, ComicColorProfile.Grayscale)]
        [TestCase(0, 10, 0, ComicColorProfile.StandardRGB)]
        [TestCase(2, 0, 6, ComicColorProfile.Unknown)]
        [TestCase(4, 0, 4, ComicColorProfile.Grayscale)]
        [TestCase(8, 2, 0, ComicColorProfile.Grayscale)]
        [TestCase(3, 1, 0, ComicColorProfile.PartialColor)]
        [TestCase(7, 3, 0, ComicColorProfile.PartialColor)]
        [TestCase(3, 7, 0, ComicColorProfile.PartialColor)]
        [TestCase(1, 3, 0, ComicColorProfile.PartialColor)]
        [TestCase(2, 8, 0, ComicColorProfile.StandardRGB)]
        [TestCase(7, 3, 9, ComicColorProfile.PartialColor)]
        [TestCase(7, 3, 11, ComicColorProfile.Unknown)]
        public void should_summarize_volume(int gray, int color, int unknown, ComicColorProfile expected)
        {
            var pages = Enumerable.Repeat(ComicColorProfile.Grayscale, gray)
                .Concat(Enumerable.Repeat(ComicColorProfile.StandardRGB, color))
                .Concat(Enumerable.Repeat(ComicColorProfile.Unknown, unknown))
                .ToList();

            ComicPageColor.Summarize(pages).Should().Be(expected);
        }

        private static byte[] Page(Func<int, int, byte[]> pixel)
        {
            var image = new byte[Width * Height * 4];

            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    pixel(x, y).CopyTo(image, ((y * Width) + x) * 4);
                }
            }

            return image;
        }

        private static int Art(int x, int y)
        {
            return (((x / 8) * 37) + ((y / 8) * 91)) % 256;
        }

        private static byte[] Gray(int shade)
        {
            return Rgba((byte)shade, (byte)shade, (byte)shade);
        }

        private static byte[] Rgba(byte red, byte green, byte blue, byte alpha = 255)
        {
            return new[] { red, green, blue, alpha };
        }

        private static byte Noise(Random random, double value)
        {
            return (byte)Math.Clamp(Math.Round(value + random.Next(-2, 3)), 0, 255);
        }

        private static byte[] Chroma(double luma, double cb, double cr)
        {
            var red = luma + (cr / 0.713);
            var blue = luma + (cb / 0.564);
            var green = (luma - (0.299 * red) - (0.114 * blue)) / 0.587;

            return Rgba((byte)Math.Clamp(Math.Round(red), 0, 255), (byte)Math.Clamp(Math.Round(green), 0, 255), (byte)Math.Clamp(Math.Round(blue), 0, 255));
        }
    }
}
