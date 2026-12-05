using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicImageHeaderFixture
    {
        private static byte[] ReadImage(string name)
        {
            return File.ReadAllBytes(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Images", name));
        }

        [TestCase("page.jp2", 1988, 3056, "JPEG 2000")]
        [TestCase("page.j2k", 1988, 3056, "JPEG 2000")]
        [TestCase("page.heic", 1988, 3056, "HEIC")]
        [TestCase("wide.heic", 1200, 1800, "HEIC")]
        [TestCase("page.jxl", 1988, 3056, "JPEG XL")]
        [TestCase("page-container.jxl", 1988, 3056, "JPEG XL")]
        public void should_read_size_from_header(string name, int width, int height, string format)
        {
            ComicImageHeader.TryReadSize(ReadImage(name), out var actualWidth, out var actualHeight, out var actualFormat).Should().BeTrue();

            actualWidth.Should().Be(width);
            actualHeight.Should().Be(height);
            actualFormat.Should().Be(format);
        }

        [TestCase("page.jp2", 40)]
        [TestCase("page.j2k", 16)]
        [TestCase("page.heic", 200)]
        [TestCase("page.jxl", 3)]
        [TestCase("page-container.jxl", 40)]
        public void should_not_read_size_from_truncated_header(string name, int length)
        {
            ComicImageHeader.TryReadSize(ReadImage(name).AsSpan(0, length), out _, out _, out _).Should().BeFalse();
        }

        [Test]
        public void should_not_read_size_from_other_data()
        {
            ComicImageHeader.TryReadSize(new byte[64], out _, out _, out _).Should().BeFalse();
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void should_read_webp_size_from_header(bool lossless, bool alpha)
        {
            var bands = alpha ? 4 : 3;
            using var image = NetVips.Image.NewFromMemory(new byte[] { 120, 80, 40, 255 }.Take(bands).ToArray().Repeat(37, 53), 37, 53, bands, NetVips.Enums.BandFormat.Uchar);

            ComicImageHeader.TryReadSize(image.WebpsaveBuffer(lossless: lossless), out var width, out var height, out var format).Should().BeTrue();

            width.Should().Be(37);
            height.Should().Be(53);
            format.Should().Be("Webp");
        }

        [TestCase("jpeg", "JPEG")]
        [TestCase("progressive", "JPEG")]
        [TestCase("icc", "JPEG")]
        [TestCase("png", "PNG")]
        [TestCase("gif", "GIF")]
        [TestCase("tiff", "TIFF")]
        public void should_read_size_of_libvips_formats_from_header(string kind, string format)
        {
            ComicImageHeader.TryReadSize(Encode(kind), out var width, out var height, out var actualFormat).Should().BeTrue();

            width.Should().Be(37);
            height.Should().Be(53);
            actualFormat.Should().Be(format);
        }

        [Test]
        public void should_read_size_of_big_endian_tiff_from_header()
        {
            var tiff = new byte[] { (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, 0, 2, 1, 0, 0, 3, 0, 0, 0, 1, 0, 37, 0, 0, 1, 1, 0, 4, 0, 0, 0, 1, 0, 0, 0, 53, 0, 0, 0, 0 };

            ComicImageHeader.TryReadSize(tiff, out var width, out var height, out var format).Should().BeTrue();

            width.Should().Be(37);
            height.Should().Be(53);
            format.Should().Be("TIFF");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_read_size_of_bigtiff_from_header(bool littleEndian)
        {
            ComicImageHeader.TryReadSize(BigTiff(littleEndian), out var width, out var height, out var format).Should().BeTrue();

            width.Should().Be(37);
            height.Should().Be(53);
            format.Should().Be("TIFF");
        }

        [Test]
        public void should_not_read_size_of_truncated_bigtiff_from_header()
        {
            ComicImageHeader.TryReadSize(BigTiff(true).AsSpan(0, 40), out _, out _, out _).Should().BeFalse();
        }

        [TestCase("jpeg", 20)]
        [TestCase("png", 20)]
        [TestCase("gif", 8)]
        [TestCase("tiff", 12)]
        public void should_not_read_size_of_libvips_formats_from_truncated_header(string kind, int length)
        {
            ComicImageHeader.TryReadSize(Encode(kind).AsSpan(0, length), out _, out _, out _).Should().BeFalse();
        }

        private static byte[] BigTiff(bool littleEndian)
        {
            var bytes = new byte[16 + 8 + (2 * 20) + 8];
            Write(bytes, 0, littleEndian ? 0x4949u : 0x4D4Du, 2, true);
            Write(bytes, 2, 43, 2, littleEndian);
            Write(bytes, 4, 8, 2, littleEndian);
            Write(bytes, 8, 16, 8, littleEndian);
            Write(bytes, 16, 2, 8, littleEndian);
            Write(bytes, 24, 256, 2, littleEndian);
            Write(bytes, 26, 3, 2, littleEndian);
            Write(bytes, 28, 1, 8, littleEndian);
            Write(bytes, 36, 37, 2, littleEndian);
            Write(bytes, 44, 257, 2, littleEndian);
            Write(bytes, 46, 16, 2, littleEndian);
            Write(bytes, 48, 1, 8, littleEndian);
            Write(bytes, 56, 53, 8, littleEndian);

            return bytes;
        }

        private static void Write(byte[] bytes, int offset, ulong value, int size, bool littleEndian)
        {
            for (var i = 0; i < size; i++)
            {
                bytes[offset + (littleEndian ? i : size - 1 - i)] = (byte)(value >> (8 * i));
            }
        }

        private static byte[] Encode(string kind)
        {
            using var image = NetVips.Image.NewFromMemory(new byte[] { 120, 80, 40 }.Repeat(37, 53), 37, 53, 3, NetVips.Enums.BandFormat.Uchar);

            return kind switch
            {
                "jpeg" => image.JpegsaveBuffer(),
                "progressive" => image.JpegsaveBuffer(interlace: true),
                "icc" => image.JpegsaveBuffer().WithIccSegment(),
                "png" => image.PngsaveBuffer(),
                "gif" => image.GifsaveBuffer(),
                _ => image.TiffsaveBuffer()
            };
        }
    }
}
