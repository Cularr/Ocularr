using System;
using System.IO;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [Category("MediaDecoder")]
    public class ComicImageReaderFixture
    {
        [Test]
        public void should_read_mime_type_from_signature()
        {
            var pixels = new byte[] { 120, 80, 40 }.Repeat(8, 8);
            using var image = NetVips.Image.NewFromMemory(pixels, 8, 8, 3, NetVips.Enums.BandFormat.Uchar);

            MimeType(pixels.ToJpeg(8, 8)).Should().Be("image/jpeg");
            MimeType(pixels.ToPng(8, 8)).Should().Be("image/png");
            MimeType(image.GifsaveBuffer()).Should().Be("image/gif");
            MimeType(image.WebpsaveBuffer()).Should().Be("image/webp");
            MimeType(new byte[] { (byte)'B', (byte)'M', 0, 0 }).Should().Be("image/bmp");
            MimeType(image.TiffsaveBuffer()).Should().BeNull();
            MimeType(Encoding.ASCII.GetBytes("<svg/>")).Should().BeNull();
            MimeType(Array.Empty<byte>()).Should().BeNull();
        }

        [TestCase(new byte[] { (byte)'I', (byte)'I', 42, 0 })]
        [TestCase(new byte[] { (byte)'M', (byte)'M', 0, 42 })]
        [TestCase(new byte[] { (byte)'I', (byte)'I', 43, 0 })]
        [TestCase(new byte[] { (byte)'M', (byte)'M', 0, 43 })]
        public void should_accept_tiff_and_bigtiff_signatures(byte[] header)
        {
            ComicImageReader.HasImageSignature(header).Should().BeTrue();
        }

        private static string MimeType(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);

            return ComicImageReader.GetMimeType(stream);
        }
    }
}
