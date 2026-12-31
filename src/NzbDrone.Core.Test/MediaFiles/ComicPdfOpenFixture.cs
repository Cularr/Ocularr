using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicPdfOpenFixture : CoreTest<ComicPdfReader>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GivenPdfReader();
        }

        private CountingStream _stream;

        private string GivenPdf(byte[] pdf)
        {
            var path = GetTempFilePath() + ".pdf";
            File.WriteAllBytes(path, pdf);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns(() => _stream = new CountingStream(path));

            return path;
        }

        [Test]
        public void should_not_scan_pdf_cut_off_before_its_trailer()
        {
            var pdf = TestBooks.Pdf("/Title (Series Title)", new string('x', 1024 * 1024));
            var path = GivenPdf(pdf[..^60]);

            Subject.Read(path, true).MediaInfo.PageCount.Should().Be(0);
            _stream.BytesRead.Should().BeLessThan(64 * 1024);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_read_pdf_with_padding_after_its_trailer()
        {
            var pdf = TestBooks.Pdf("/Title (Series Title)", null);
            var path = GivenPdf(pdf.Concat(new byte[512]).ToArray());

            Subject.Read(path, true).MediaInfo.PageCount.Should().Be(1);
        }

        [Test]
        public void should_not_crash_on_deeply_nested_pdf_objects()
        {
            var nested = string.Concat(Enumerable.Repeat("<< /A ", 10_000)) + "1" + string.Concat(Enumerable.Repeat(" >>", 10_000));
            var path = GivenPdf(TestBooks.Pdf("/Title (Series Title) /Junk " + nested, null));

            Subject.Read(path, true).MediaInfo.PageCount.Should().Be(0);
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
