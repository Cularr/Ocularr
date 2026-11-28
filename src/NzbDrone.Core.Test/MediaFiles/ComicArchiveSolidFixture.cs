using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using SharpCompress.Archives;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicArchiveSolidFixture : CoreTest<ComicArchiveService>
    {
        private static readonly byte[] Page = { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4 };

        private string SolidArchive => Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Archives", "solid.cb7");

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicContainerInspector();
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns((string path) => File.Exists(path));
        }

        [Test]
        public void should_read_solid_7z_in_one_pass()
        {
            using var file = new CountingStream(SolidArchive);

            using (var archive = ArchiveFactory.OpenArchive(file))
            using (var reader = archive.ExtractAllEntries())
            {
                while (reader.MoveToNextEntry())
                {
                    using var entry = reader.OpenEntryStream();
                    entry.CopyTo(Stream.Null);
                }
            }

            file.BytesRead.Should().BeLessThan(3 * file.Length);
        }

        [Test]
        public void should_read_every_requested_page_of_solid_7z()
        {
            var pages = Subject.GetImageEntries(SolidArchive);

            Subject.ReadEntries(SolidArchive, pages).Select(e => e.Entry).Should().BeEquivalentTo(pages);
            pages.Should().HaveCount(40);
        }

        [Test]
        public void should_report_intact_solid_7z()
        {
            Subject.IsIntact(SolidArchive).Should().BeTrue();
        }

        [Test]
        public void should_report_intact_tar()
        {
            var path = TestArchives.CreateTar(GetTempFilePath() + ".cbt", ("001.jpg", Page, '0', null), ("002.jpg", Page, '0', null));

            Subject.IsIntact(path).Should().BeTrue();
        }

        [Test]
        public void should_report_truncated_tar_as_damaged()
        {
            var path = TestArchives.CreateTar(GetTempFilePath() + ".cbt", ("001.jpg", new byte[4096], '0', null), ("002.jpg", new byte[4096], '0', null));
            var bytes = File.ReadAllBytes(path);
            File.WriteAllBytes(path, bytes[..1000]);

            Subject.IsIntact(path).Should().BeFalse();
        }
    }
}
