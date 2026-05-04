using System.IO;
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
            result.Format.Should().Be("AVIF");
            result.Color.Should().Be(color);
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

            result.Color.Should().Be(color);
        }
    }
}
