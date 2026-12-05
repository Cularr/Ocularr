using System.IO;
using Moq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Test.Common.AutoMoq;

namespace NzbDrone.Core.Test.MediaFiles
{
    public static class ComicReaderMockerExtensions
    {
        public static void GivenComicContainerInspector(this AutoMoqer mocker)
        {
            var disk = new Mock<IDiskProvider>();
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(d => d.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            disk.Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns<string>(File.OpenRead);

            mocker.SetConstant<IComicContainerInspector>(new ComicContainerInspector(disk.Object));
        }

        public static void GivenVipsImageService(this AutoMoqer mocker)
        {
            mocker.SetConstant<IVipsImageService>(new VipsImageService(mocker.Resolve<Logger>()));
        }

        public static void GivenCbzPageWriter(this AutoMoqer mocker)
        {
            mocker.SetConstant<IComicCbzPageWriter>(new ComicCbzPageWriter(mocker.Resolve<IComicArchiveService>(), mocker.Resolve<IComicInfoXmlWriter>(), mocker.Resolve<IDiskProvider>(), mocker.Resolve<IComicContainerInspector>(), mocker.Resolve<IComicPdfReader>(), mocker.Resolve<IComicPdfPageImages>(), mocker.Resolve<Logger>()));
        }

        public static void GivenPdfReader(this AutoMoqer mocker)
        {
            var decoder = new ComicPdfStreamDecoder();
            var inspector = new ComicPdfImageInspector(decoder);

            mocker.GivenVipsImageService();

            mocker.SetConstant<IComicPdfSafety>(new ComicPdfSafety(decoder, new ComicPdfTokenizer()));
            mocker.SetConstant<IComicPdfPageSampler>(new ComicPdfPageSampler(new ComicPdfColor(inspector, mocker.Resolve<IVipsImageService>())));
            mocker.SetConstant<IComicPdfPageImages>(new ComicPdfPageImages(inspector));
            mocker.SetConstant<IPdfMetadataReader>(mocker.Resolve<PdfMetadataReader>());
            mocker.SetConstant<IComicPdfReader>(mocker.Resolve<ComicPdfReader>());
        }

        public static void GivenComicInfoReaders(this AutoMoqer mocker)
        {
            mocker.GivenVipsImageService();
            mocker.SetConstant<IComicTagReader>(new ComicTagReader());
            mocker.SetConstant<IComicEbookInfoReader>(new ComicEbookInfoReader(mocker.Resolve<IDiskProvider>(), mocker.Resolve<IVipsImageService>(), mocker.Resolve<Logger>()));
            mocker.SetConstant<IComicBookReader>(new ComicBookReader(mocker.Resolve<IDiskProvider>(), mocker.Resolve<IComicReadCache>(), new EpubMetadataReader(mocker.Resolve<Logger>()), new MobiMetadataReader(mocker.Resolve<Logger>()), mocker.Resolve<IComicEbookInfoReader>(), mocker.Resolve<Logger>()));
        }
    }
}
