using System;
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using NLog;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [Category("MediaDecoder")]
    public class VipsImageServiceFixture : CoreTest<VipsImageService>
    {
        [TestCase("color.avif", ComicColorProfile.StandardRGB)]
        [TestCase("gray.avif", ComicColorProfile.Grayscale)]
        public void should_decode_avif_pixels(string name, ComicColorProfile color)
        {
            using var stream = File.OpenRead(ImagePath(name));

            var result = Subject.ReadPage(stream);

            result.Width.Should().Be(16);
            result.Height.Should().Be(24);
            result.ImageFormat.Should().Be("AVIF");
            result.ColorProfile.Should().Be(color);
        }

        [TestCase(90, 90, 90, ComicColorProfile.Grayscale)]
        [TestCase(220, 30, 60, ComicColorProfile.StandardRGB)]
        public void should_detect_color_from_pixels_instead_of_rgb_encoding(byte red, byte green, byte blue, ComicColorProfile color)
        {
            using var stream = new MemoryStream(MediaFixtureStore.ReadPage($"ColorDetection/Pages/rgb_{red}-{green}-{blue}_16x24.png"));

            var result = Subject.ReadPage(stream);

            result.ColorProfile.Should().Be(color);
        }

        [TestCase(40)]
        [TestCase(75)]
        [TestCase(95)]
        public void should_read_jpeg_quality(int quality)
        {
            using var stream = new MemoryStream(MediaFixtureStore.ReadPage($"QualityFormats/JpegQuality/rgb_120-80-40_64x96_q{quality}.jpg"));

            var result = Subject.ReadPage(stream);

            result.ImageFormat.Should().Be("JPEG");
            result.JpegQuality.Should().Be(quality);
        }

        [TestCase(40)]
        [TestCase(75)]
        [TestCase(95)]
        public void should_read_jpeg_quality_of_libvips_jpeg(int quality)
        {
            using var stream = new MemoryStream(new byte[] { 120, 80, 40 }.Repeat(64, 96).ToJpeg(64, 96, quality: quality));

            Subject.ReadPage(stream).JpegQuality.Should().Be(quality);
        }

        [Test]
        public void should_not_read_jpeg_quality_from_png()
        {
            using var stream = new MemoryStream(MediaFixtureStore.ReadPage("QualityFormats/JpegQuality/rgb_120-80-40_64x96.png"));

            Subject.ReadPage(stream).JpegQuality.Should().BeNull();
        }

        [TestCase("VipsForeignLoadJpegBuffer", true)]
        [TestCase("VipsForeignLoadPngBuffer", true)]
        [TestCase("VipsForeignLoadWebpBuffer", true)]
        [TestCase("VipsForeignLoadNsgifBuffer", true)]
        [TestCase("VipsForeignLoadTiffBuffer", true)]
        [TestCase("VipsForeignLoadHeifBuffer", true)]
        [TestCase("VipsForeignLoadPdfBuffer", false)]
        [TestCase("VipsForeignLoadPdfiumBuffer", false)]
        [TestCase("VipsForeignLoadSvgBuffer", false)]
        [TestCase("VipsForeignLoadMagickBuffer", false)]
        [TestCase("VipsForeignLoadMagick7Buffer", false)]
        [TestCase(null, false)]
        public void should_only_allow_page_loaders(string loader, bool allowed)
        {
            Subject.IsPageLoader(loader).Should().Be(allowed);
        }

        [Test]
        public void should_read_tiff_pages_with_libvips()
        {
            using var page = NetVips.Image.Black(16, 24, bands: 3).Linear(new double[] { 1, 1, 1 }, new double[] { 220, 30, 60 }).Cast(NetVips.Enums.BandFormat.Uchar);
            using var stream = new MemoryStream(page.TiffsaveBuffer());

            var result = Subject.ReadPage(stream);

            result.Width.Should().Be(16);
            result.Height.Should().Be(24);
            result.ImageFormat.Should().Be("TIFF");
            result.ColorProfile.Should().Be(ComicColorProfile.StandardRGB);
        }

        [TestCase("page.jp2", "JPEG 2000")]
        [TestCase("page.j2k", "JPEG 2000")]
        [TestCase("page.heic", "HEIC")]
        [TestCase("page.jxl", "JPEG XL")]
        [TestCase("page-container.jxl", "JPEG XL")]
        public void should_read_size_of_pages_without_decoder_from_header(string name, string format)
        {
            var bytes = File.ReadAllBytes(ImagePath(name));
            using var stream = new MemoryStream(bytes);

            ComicImageReader.HasImageSignature(bytes).Should().BeTrue();

            var result = Subject.ReadPage(stream);

            result.Width.Should().Be(1988);
            result.Height.Should().Be(3056);
            result.ImageFormat.Should().Be(format);
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [TestCase(1988)]
        [TestCase(-1988)]
        public void should_read_size_of_bmp_pages_from_header(int height)
        {
            using var stream = new MemoryStream(Bmp(1200, height));

            var result = Subject.ReadPage(stream);

            result.Width.Should().Be(1200);
            result.Height.Should().Be(1988);
            result.ImageFormat.Should().Be("BMP");
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [Test]
        public void should_read_size_of_os2_bmp_pages_from_header()
        {
            using var stream = new MemoryStream(Os2Bmp(320, 480));

            var result = Subject.ReadPage(stream);

            result.Width.Should().Be(320);
            result.Height.Should().Be(480);
            result.ImageFormat.Should().Be("BMP");
        }

        [Test]
        public void should_reject_svg_pages()
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"16\" height=\"24\"><rect width=\"16\" height=\"24\" fill=\"red\"/></svg>"));

            Assert.Throws<NotSupportedException>(() => Subject.ReadPage(stream));
        }

        [Test]
        public void should_reject_unknown_pages()
        {
            using var stream = new MemoryStream(Encoding.ASCII.GetBytes("not an image at all"));

            Assert.Throws<NotSupportedException>(() => Subject.ReadPage(stream));
        }

        [Test]
        public void should_read_dimensions_without_decoding_pixel_bomb()
        {
            using var page = NetVips.Image.Black(30000, 30000).Cast(NetVips.Enums.BandFormat.Uchar);
            using var stream = new MemoryStream(page.PngsaveBuffer(compression: 9));

            var result = Subject.ReadPage(stream);

            result.Width.Should().Be(30000);
            result.Height.Should().Be(30000);
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [Test]
        public void should_reject_image_larger_than_limit()
        {
            using var stream = new MemoryStream(new byte[2048]);

            Assert.Throws<InvalidDataException>(() => Subject.ReadPage(stream, 1024));
        }

        [Test]
        public void should_return_size_of_webp_above_pixel_limit_without_opening()
        {
            using var image = NetVips.Image.NewFromMemory(new byte[] { 120, 80, 40, 255 }.Repeat(16, 16), 16, 16, 4, NetVips.Enums.BandFormat.Uchar);
            var bytes = image.WebpsaveBuffer();
            Encoding.ASCII.GetString(bytes, 12, 4).Should().Be("VP8X");
            bytes[24] = bytes[27] = 0xFF;
            bytes[25] = bytes[28] = 0x3F;
            bytes[26] = bytes[29] = 0x00;

            var result = Subject.ReadPage(new MemoryStream(bytes));

            result.Width.Should().Be(16384);
            result.Height.Should().Be(16384);
            result.ImageFormat.Should().Be("Webp");
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [Test]
        public void should_open_large_webp_pages_only_inside_large_image_gate()
        {
            using var page = NetVips.Image.Black(6000, 5000, bands: 3).Cast(NetVips.Enums.BandFormat.Uchar);
            var webp = page.WebpsaveBuffer(lossless: true);
            var memory = NetVips.Stats.Mem;

            Subject.LargeImageGate.Wait();

            var read = System.Threading.Tasks.Task.Run(() => Subject.ReadPage(new MemoryStream(webp)));

            try
            {
                read.Wait(1000).Should().BeFalse();
                (NetVips.Stats.Mem - memory).Should().BeLessThan(6000 * 5000);
            }
            finally
            {
                Subject.LargeImageGate.Release();
            }

            read.Wait(60000).Should().BeTrue();
            read.Result.Width.Should().Be(6000);
            read.Result.ImageFormat.Should().Be("Webp");
        }

        [Test]
        public void should_read_jpeg_pages_from_header_without_libvips()
        {
            Subject.Available = false;

            var result = Subject.ReadPage(new MemoryStream(new byte[] { 120, 80, 40 }.Repeat(64, 96).ToJpeg(64, 96, quality: 75)));

            result.Width.Should().Be(64);
            result.Height.Should().Be(96);
            result.ImageFormat.Should().Be("JPEG");
            result.JpegQuality.Should().Be(75);
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
            result.TopEdge.Should().BeNull();
        }

        [TestCase("PNG")]
        [TestCase("GIF")]
        [TestCase("TIFF")]
        [TestCase("Webp")]
        public void should_read_page_size_from_header_without_libvips(string format)
        {
            using var image = NetVips.Image.NewFromMemory(new byte[] { 120, 80, 40 }.Repeat(64, 96), 64, 96, 3, NetVips.Enums.BandFormat.Uchar);
            var bytes = format switch { "PNG" => image.PngsaveBuffer(), "GIF" => image.GifsaveBuffer(), "TIFF" => image.TiffsaveBuffer(), _ => image.WebpsaveBuffer() };
            Subject.Available = false;

            var result = Subject.ReadPage(new MemoryStream(bytes));

            result.Width.Should().Be(64);
            result.Height.Should().Be(96);
            result.ImageFormat.Should().Be(format);
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [Test]
        public void should_reject_svg_pages_and_covers_without_libvips()
        {
            Subject.Available = false;

            Assert.Throws<NotSupportedException>(() => Subject.ReadPage(new MemoryStream(Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"16\" height=\"24\"/>"))));
            Assert.Throws<NotSupportedException>(() => Subject.Resize("poster.jpg", "poster-250.jpg", 250));
        }

        [Test]
        public void should_open_cmyk_pages_without_embedded_profile()
        {
            using var cmyk = NetVips.Image.NewFromMemory(new byte[] { 0, 200, 200, 0 }.Repeat(64, 96), 64, 96, 4, NetVips.Enums.BandFormat.Uchar).Copy(interpretation: NetVips.Enums.Interpretation.Cmyk);
            var jpeg = cmyk.JpegsaveBuffer().WithIccSegment();

            using (var loaded = NetVips.Image.NewFromBuffer(jpeg))
            {
                loaded.Contains("icc-profile-data").Should().BeTrue();
            }

            using var page = Subject.OpenPage(jpeg);

            page.Contains("icc-profile-data").Should().BeFalse();
            Subject.ReadPage(new MemoryStream(jpeg)).ColorProfile.Should().Be(ComicColorProfile.StandardRGB);
        }

        [Test]
        public void should_reject_truncated_png()
        {
            var png = new byte[] { 120, 80, 40 }.Repeat(300, 400).ToPng(300, 400);

            Assert.Catch<Exception>(() => Subject.ReadPage(new MemoryStream(png.Take(png.Length / 2).ToArray())));
        }

        [Test]
        public void should_keep_reading_truncated_jpeg()
        {
            var jpeg = new byte[] { 120, 80, 40 }.Repeat(300, 400).ToJpeg(300, 400);

            var result = Subject.ReadPage(new MemoryStream(jpeg.Take(jpeg.Length * 3 / 4).ToArray()));

            result.Width.Should().Be(300);
            result.Height.Should().Be(400);
        }

        [Test]
        public void should_block_libvips_loaders_outside_allow_list()
        {
            Subject.IsPageLoader("VipsForeignLoadJpegBuffer").Should().BeTrue();

            NetVips.Image.FindLoadBuffer(Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"16\" height=\"24\"/>")).Should().BeNull();
            NetVips.Image.FindLoadBuffer(new byte[] { 120, 80, 40 }.Repeat(8, 8).ToJpeg(8, 8)).Should().Be("VipsForeignLoadJpegBuffer");
        }

        [Test]
        public void should_not_keep_page_buffers_in_libvips_cache()
        {
            Subject.IsPageLoader(null).Should().BeFalse();

            NetVips.Cache.Max.Should().Be(0);
        }

        [Test]
        public void should_log_libvips_warnings_through_nlog()
        {
            var target = new MemoryTarget("libvips-test") { Layout = "${message}" };
            var configuration = LogManager.Configuration;
            configuration.AddRule(LogLevel.Trace, LogLevel.Fatal, target, "*");
            LogManager.ReconfigExistingLoggers();

            try
            {
                var jpeg = new byte[] { 120, 80, 40 }.Repeat(300, 400).ToJpeg(300, 400);
                Subject.ReadPage(new MemoryStream(jpeg.Take(jpeg.Length * 3 / 4).ToArray()));

                target.Logs.Should().Contain(l => l.Contains("VIPS", StringComparison.Ordinal));
            }
            finally
            {
                configuration.RemoveTarget(target.Name);
                LogManager.ReconfigExistingLoggers();
            }
        }

        private static string ImagePath(string name)
        {
            return Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Images", name);
        }

        private static byte[] Bmp(int width, int height)
        {
            var bytes = new byte[54 + 64];
            bytes[0] = (byte)'B';
            bytes[1] = (byte)'M';
            BitConverter.GetBytes(bytes.Length).CopyTo(bytes, 2);
            BitConverter.GetBytes(54).CopyTo(bytes, 10);
            BitConverter.GetBytes(40).CopyTo(bytes, 14);
            BitConverter.GetBytes(width).CopyTo(bytes, 18);
            BitConverter.GetBytes(height).CopyTo(bytes, 22);
            BitConverter.GetBytes((short)1).CopyTo(bytes, 26);
            BitConverter.GetBytes((short)24).CopyTo(bytes, 28);

            return bytes;
        }

        private static byte[] Os2Bmp(short width, short height)
        {
            var bytes = new byte[26 + 64];
            bytes[0] = (byte)'B';
            bytes[1] = (byte)'M';
            BitConverter.GetBytes(bytes.Length).CopyTo(bytes, 2);
            BitConverter.GetBytes(26).CopyTo(bytes, 10);
            BitConverter.GetBytes(12).CopyTo(bytes, 14);
            BitConverter.GetBytes(width).CopyTo(bytes, 18);
            BitConverter.GetBytes(height).CopyTo(bytes, 20);
            BitConverter.GetBytes((short)1).CopyTo(bytes, 22);
            BitConverter.GetBytes((short)24).CopyTo(bytes, 24);

            return bytes;
        }
    }
}
