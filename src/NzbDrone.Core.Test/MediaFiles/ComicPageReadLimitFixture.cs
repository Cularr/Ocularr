using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicPageReadLimitFixture : CoreTest<ComicArchiveService>
    {
        private static readonly byte[] JpegHeader = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1 };

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns((string path) => File.Exists(path));
        }

        private static byte[] Page(int size)
        {
            var page = new byte[size];
            JpegHeader.CopyTo(page, 0);

            return page;
        }

        [Test]
        public void should_not_read_page_declared_larger_than_sample_limit()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", CompressionLevel.Optimal, ("p1.jpg", Page(70 * 1024 * 1024)), ("p2.jpg", Page(1024)));

            var entries = Subject.ReadEntries(path, ["p1.jpg", "p2.jpg"]).Select(e => e.Entry).ToList();

            entries.Should().Equal("p2.jpg");
        }

        [Test]
        public void should_not_buffer_page_without_image_signature()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", CompressionLevel.Optimal, ("p1.png", new byte[4 * 1024 * 1024]), ("p2.jpg", Page(1024)));

            var entries = Subject.ReadEntries(path, ["p1.png", "p2.jpg"]).Select(e => e.Entry).ToList();

            entries.Should().Equal("p2.jpg");
        }

        [Test]
        public void should_size_page_buffer_from_declared_size()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", CompressionLevel.Optimal, ("p1.jpg", Page(300_000)));

            var data = Subject.ReadEntries(path, ["p1.jpg"]).Single().Data;

            data.Capacity.Should().Be(300_000);
        }

        [Test]
        public void should_not_buffer_folder_page_without_image_signature()
        {
            var pages = ComicPageSampler.ReadPages("folder", [0, 1], i => new MemoryStream(i == 0 ? Encoding.ASCII.GetBytes("not an image") : Page(1024))).Select(p => p.Index).ToList();

            pages.Should().Equal(1);
        }
    }
}
