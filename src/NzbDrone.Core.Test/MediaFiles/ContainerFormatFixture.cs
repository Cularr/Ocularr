using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ContainerFormatFixture : CoreTest<ComicFileInfoReader>
    {
        [Test]
        [Ignore("TODO: Create Files/MIME/ test files with proper magic bytes")]
        public void should_detect_cbz_by_magic_bytes()
        {
            var path = GetTestPath("Files/MIME/test.cbz");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("cbz");
        }

        [Test]
        [Ignore("TODO: Create Files/MIME/ test files with proper magic bytes")]
        public void should_detect_cbr_by_magic_bytes()
        {
            var path = GetTestPath("Files/MIME/test.cbr");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("cbr");
        }

        [Test]
        [Ignore("TODO: Create Files/MIME/ test files with proper magic bytes")]
        public void should_detect_cb7_by_magic_bytes()
        {
            var path = GetTestPath("Files/MIME/test.cb7");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("cb7");
        }

        [Test]
        [Ignore("TODO: Create Files/MIME/ test files with proper magic bytes")]
        public void should_detect_pdf_by_magic_bytes()
        {
            var path = GetTestPath("Files/MIME/test.pdf");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("pdf");
        }

        [Test]
        [Ignore("TODO: Create Files/MIME/ test files with proper magic bytes")]
        public void should_use_mime_over_extension_when_they_conflict()
        {
            var path = GetTestPath("Files/MIME/cbz_renamed_to.cbr");
            var result = Subject.GetContainerFormat(path);

            result.Should().Be("cbz");
        }
    }
}
