using System;
using System.Linq;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicJpegQualityFixture
    {
        private static readonly int[] Luminance =
        {
            16, 11, 10, 16, 24, 40, 51, 61, 12, 12, 14, 19, 26, 58, 60, 55,
            14, 13, 16, 24, 40, 57, 69, 56, 14, 17, 22, 29, 51, 87, 80, 62,
            18, 22, 37, 56, 68, 109, 103, 77, 24, 35, 55, 64, 81, 104, 113, 92,
            49, 64, 78, 87, 103, 121, 120, 101, 72, 92, 95, 98, 112, 100, 103, 99
        };

        private static readonly int[] NaturalOrder =
        {
            0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5,
            12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
            35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51,
            58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63
        };

        [TestCase(10)]
        [TestCase(50)]
        [TestCase(75)]
        [TestCase(90)]
        [TestCase(100)]
        public void should_read_quality_of_libvips_jpeg(int quality)
        {
            ComicJpegQuality.Read(new byte[] { 120, 80, 40 }.Repeat(32, 32).ToJpeg(32, 32, quality: quality)).Should().Be(quality);
        }

        [TestCase(40)]
        [TestCase(75)]
        [TestCase(95)]
        public void should_read_quality_of_imagesharp_jpeg(int quality)
        {
            ComicJpegQuality.Read(MediaFixtureStore.ReadPage($"QualityFormats/JpegQuality/rgb_120-80-40_64x96_q{quality}.jpg")).Should().Be(quality);
        }

        [Test]
        public void should_read_sixteen_bit_table()
        {
            var table = new byte[1 + 128];
            table[0] = 0x10;

            for (var i = 0; i < 64; i++)
            {
                table[1 + (2 * i)] = (byte)(Luminance[NaturalOrder[i]] >> 8);
                table[2 + (2 * i)] = (byte)Luminance[NaturalOrder[i]];
            }

            ComicJpegQuality.Read(Jpeg(Segment(0xDB, table))).Should().Be(50);
        }

        [Test]
        public void should_not_read_quality_without_table_zero()
        {
            var table = new byte[1 + 64];
            table[0] = 0x01;
            NaturalOrder.Select(n => (byte)Luminance[n]).ToArray().CopyTo(table, 1);

            ComicJpegQuality.Read(Jpeg(Segment(0xDB, table))).Should().BeNull();
        }

        [Test]
        public void should_not_read_quality_from_non_jpeg()
        {
            ComicJpegQuality.Read(new byte[] { 120, 80, 40 }.Repeat(8, 8).ToPng(8, 8)).Should().BeNull();
            ComicJpegQuality.Read(Encoding.ASCII.GetBytes("not a jpeg")).Should().BeNull();
            ComicJpegQuality.Read(Array.Empty<byte>()).Should().BeNull();
        }

        [Test]
        public void should_not_throw_on_truncated_jpeg()
        {
            var jpeg = new byte[] { 120, 80, 40 }.Repeat(16, 16).ToJpeg(16, 16);

            for (var length = 0; length < Math.Min(jpeg.Length, 400); length++)
            {
                var prefix = jpeg.AsSpan(0, length).ToArray();
                Action read = () => ComicJpegQuality.Read(prefix);
                read.Should().NotThrow();
            }
        }

        [Test]
        public void should_not_throw_on_odd_segments()
        {
            Action shortLength = () => ComicJpegQuality.Read(new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0x00, 0x01, 0x00 });
            Action longLength = () => ComicJpegQuality.Read(new byte[] { 0xFF, 0xD8, 0xFF, 0xDB, 0x7F, 0xFF, 0x00, 0x10 });
            Action shortTable = () => ComicJpegQuality.Read(Jpeg(Segment(0xDB, new byte[] { 0x00, 16, 11, 10 })));
            Action fill = () => ComicJpegQuality.Read(new byte[] { 0xFF, 0xD8, 0xFF, 0xFF, 0xFF, 0xD9 });

            shortLength.Should().NotThrow();
            longLength.Should().NotThrow();
            shortTable.Should().NotThrow();
            fill.Should().NotThrow();
            ComicJpegQuality.Read(Jpeg(Segment(0xDB, new byte[] { 0x00, 16, 11, 10 }))).Should().BeNull();
        }

        private static byte[] Segment(byte marker, byte[] payload)
        {
            var length = payload.Length + 2;

            return new byte[] { 0xFF, marker, (byte)(length >> 8), (byte)length }.Concat(payload).ToArray();
        }

        private static byte[] Jpeg(byte[] segments)
        {
            return new byte[] { 0xFF, 0xD8 }.Concat(segments).Concat(Segment(0xDA, new byte[] { 0x01, 0x01, 0x00, 0x00, 0x3F, 0x00 })).Concat(new byte[] { 0xFF, 0xD9 }).ToArray();
        }
    }
}
