using System.Collections.Generic;
using System.IO;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicPdfReaderFixture : CoreTest<ComicPdfReader>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GivenPdfReader();
            _streams.Clear();
        }

        private readonly List<FileStream> _streams = new();

        private string GivenPdf()
        {
            var path = GetTempFilePath() + ".pdf";
            File.WriteAllBytes(path, TestBooks.Pdf("/Title (Series Title)", null));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns(() =>
            {
                var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
                _streams.Add(stream);
                return stream;
            });

            return path;
        }

        [Test]
        public void should_serve_import_read_from_identification_open()
        {
            var path = GivenPdf();

            using (Subject.KeepOpen())
            {
                Subject.Read(path, false);
                Subject.Read(path, true).MediaInfo.PageCount.Should().Be(1);
            }

            Mocker.GetMock<IDiskProvider>().Verify(s => s.OpenReadStream(path), Times.Once());
        }

        [Test]
        public void should_close_documents_left_open_by_identification()
        {
            var path = GivenPdf();

            using (Subject.KeepOpen())
            {
                Subject.Read(path, false);
            }

            _streams.Should().ContainSingle().Which.CanRead.Should().BeFalse();
        }

        [Test]
        public void should_flag_password_protected_pdf()
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Archives", "encrypted.pdf");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns(() => new FileStream(path, FileMode.Open, FileAccess.Read));

            Subject.Read(path, true).MediaInfo.IsEncrypted.Should().BeTrue();
        }

        [Test]
        public void should_return_empty_for_non_pdf()
        {
            var path = GetTempFilePath() + ".pdf";
            File.WriteAllBytes(path, Encoding.ASCII.GetBytes("not a pdf"));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns(() => new FileStream(path, FileMode.Open, FileAccess.Read));

            Subject.Read(path, false).Metadata.IsEmpty.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
