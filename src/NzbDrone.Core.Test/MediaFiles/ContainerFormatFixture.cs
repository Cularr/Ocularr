using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [Category("MediaFiles")]
    [NonParallelizable]
    public class ContainerFormatFixture : CoreTest<ComicFileInfoReader>
    {
        [SetUp]
        public void GivenReaders()
        {
            Mocker.GivenComicContainerInspector();
            Mocker.GivenComicInfoReaders();
        }

        private string _media;

        [OneTimeSetUp]
        public async Task PrepareMedia()
        {
            _media = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Media");
            await MediaFixtureStore.EnsureAvailable(_media, MediaFixtureCatalog.Load().Select(c => c.Path).ToArray(), MediaFixtureStore.DownloadRelease);
        }

        [Test]
        public void should_detect_cbz_by_magic_bytes()
        {
            var path = Path.Combine(_media, "ArchiveFormats", "format_cbz.cbz");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("cbz");
        }

        [Test]
        public void should_detect_cbr_by_magic_bytes()
        {
            var path = Path.Combine(_media, "ArchiveFormats", "format_cbr.cbr");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("cbr");
        }

        [Test]
        public void should_detect_cb7_by_magic_bytes()
        {
            var path = Path.Combine(_media, "ArchiveFormats", "format_cb7.cb7");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("cb7");
        }

        [Test]
        public void should_detect_pdf_by_magic_bytes()
        {
            var path = Path.Combine(_media, "ArchiveFormatSpecific", "PDF", "pdf_with_images.pdf");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("pdf");
        }

        [TestCase("ArchiveFormats/format_cbz.cbz", ".cbr", "cbz")]
        [TestCase("ArchiveFormats/format_cbr.cbr", ".cbz", "cbr")]
        [TestCase("ArchiveFormats/format_cb7.cb7", ".cbz", "cb7")]
        [TestCase("ArchiveFormatSpecific/PDF/pdf_with_images.pdf", ".cbz", "pdf")]
        public void should_use_mime_over_extension_when_they_conflict(string fixture, string extension, string expected)
        {
            var path = GetTempFilePath() + extension;
            File.Copy(Path.Combine(_media, fixture), path);
            var result = Subject.GetContainerFormat(path);

            result.Should().Be(expected);
        }
    }
}
