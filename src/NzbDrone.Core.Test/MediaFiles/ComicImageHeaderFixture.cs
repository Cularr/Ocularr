using System;
using System.IO;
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
    }
}
