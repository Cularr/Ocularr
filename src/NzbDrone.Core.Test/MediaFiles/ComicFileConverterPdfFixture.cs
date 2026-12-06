using System;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;
using UglyToad.PdfPig;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileConverterPdfFixture : CoreTest<ComicFileConverter>
    {
        [Test]
        public void should_open_pdf_through_shared_reader()
        {
            var path = Path.Combine(TempFolder, "chapter.pdf");
            File.WriteAllBytes(path, TestBooks.Pdf("/Title (Series Title)", null));
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(path)).Returns(true);
            Mocker.GivenCbzPageWriter();

            Subject.ConvertToCbz(path);

            Mocker.GetMock<IComicPdfReader>().Verify(r => r.Open(path, It.IsAny<Func<PdfDocument, bool, int>>()), Times.Once());
        }
    }
}
