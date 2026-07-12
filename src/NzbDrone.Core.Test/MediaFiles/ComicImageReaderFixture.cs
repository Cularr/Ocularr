using System;
using System.IO;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [Category("MediaDecoder")]
    public class ComicImageReaderFixture
    {
        [TestCase("color.avif", ComicColorProfile.StandardRGB)]
        [TestCase("gray.avif", ComicColorProfile.Grayscale)]
        public void should_decode_avif_pixels(string name, ComicColorProfile color)
        {
            using var stream = File.OpenRead(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Images", name));

            var result = ComicImageReader.Read(stream);

            result.Width.Should().Be(16);
            result.Height.Should().Be(24);
            result.ImageFormat.Should().Be("AVIF");
            result.ColorProfile.Should().Be(color);
        }

        [TestCase(90, 90, 90, ComicColorProfile.Grayscale)]
        [TestCase(220, 30, 60, ComicColorProfile.StandardRGB)]
        public void should_detect_color_from_pixels_instead_of_rgb_encoding(byte red, byte green, byte blue, ComicColorProfile color)
        {
            using var image = new Image<Rgb24>(16, 24, new Rgb24(red, green, blue));
            using var stream = new MemoryStream();
            image.SaveAsPng(stream);
            stream.Position = 0;

            var result = ComicImageReader.Read(stream);

            result.ColorProfile.Should().Be(color);
        }

        [Test]
        public void should_read_dimensions_without_decoding_pixel_bomb()
        {
            using var stream = new MemoryStream(PngHeader(30000, 30000));

            var result = ComicImageReader.Read(stream);

            result.Width.Should().Be(30000);
            result.Height.Should().Be(30000);
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [Test]
        public void should_reject_image_larger_than_limit()
        {
            using var stream = new MemoryStream(new byte[2048]);

            Assert.Throws<InvalidDataException>(() => ComicImageReader.Read(stream, 1024));
        }

        private static byte[] PngHeader(int width, int height)
        {
            using var stream = new MemoryStream();
            stream.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

            var ihdr = new byte[13];
            WriteInt(ihdr, 0, width);
            WriteInt(ihdr, 4, height);
            ihdr[8] = 8;
            ihdr[9] = 2;
            WriteChunk(stream, "IHDR", ihdr);
            WriteChunk(stream, "IEND", Array.Empty<byte>());

            return stream.ToArray();
        }

        private static void WriteChunk(Stream stream, string type, byte[] data)
        {
            var length = new byte[4];
            WriteInt(length, 0, data.Length);
            stream.Write(length);

            var typeAndData = new byte[4 + data.Length];
            Encoding.ASCII.GetBytes(type).CopyTo(typeAndData, 0);
            data.CopyTo(typeAndData, 4);
            stream.Write(typeAndData);

            var crc = new byte[4];
            WriteInt(crc, 0, (int)Crc32(typeAndData));
            stream.Write(crc);
        }

        private static uint Crc32(byte[] data)
        {
            var crc = 0xFFFFFFFFu;

            foreach (var b in data)
            {
                crc ^= b;

                for (var i = 0; i < 8; i++)
                {
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
                }
            }

            return ~crc;
        }

        private static void WriteInt(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }
    }
}
