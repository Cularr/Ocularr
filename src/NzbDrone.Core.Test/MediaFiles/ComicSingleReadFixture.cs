using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;
using NzbDrone.Test.Common;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicSingleReadFixture : CoreTest<EvidenceReader>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IComicReadCache>(Mocker.Resolve<ComicReadCache>());
            Mocker.GivenPdfReader();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize(It.IsAny<string>())).Returns(1000);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(It.IsAny<string>())).Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        }

        private void ImportFile(string path)
        {
            Subject.ReadForImport(new[] { path });
            Mocker.Resolve<ComicFileInfoReader>().GetComicInfo(path);
        }

        [Test]
        public void should_read_archive_metadata_and_page_list_once_per_import()
        {
            var path = @"C:\Downloads\Saga 001.cbz".AsOsAgnostic();

            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(path)).Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Saga" } });
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.GetImageEntries(path)).Returns(new List<string> { "001.jpg" });
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ReadEntries(path, It.IsAny<IReadOnlyCollection<string>>())).Returns(new List<ComicArchiveData>());

            ImportFile(path);

            Mocker.GetMock<IComicArchiveMetadataReader>().Verify(s => s.ExtractMetadata(path), Times.Once());
            Mocker.GetMock<IComicArchiveService>().Verify(s => s.GetImageEntries(path), Times.Once());
        }

        private static byte[] Jpeg()
        {
            using var image = new Image<L8>(140, 200);
            using var stream = new MemoryStream();
            image.SaveAsJpeg(stream);

            return stream.ToArray();
        }

        private string GivenArchive(bool readablePages = true)
        {
            var path = @"C:\Downloads\Saga 001.cbz".AsOsAgnostic();
            var page = Jpeg();

            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(path)).Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Saga" } });
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.GetImageEntries(path)).Returns(new List<string> { "001.jpg" });
            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.ReadEntries(path, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(() => readablePages ? new List<ComicArchiveData> { new("001.jpg", new MemoryStream(page)) } : new List<ComicArchiveData>());

            return path;
        }

        [Test]
        public void should_sample_archive_pages_again_when_no_page_could_be_read()
        {
            var path = GivenArchive(false);
            var reader = Mocker.Resolve<ComicFileInfoReader>();

            reader.GetComicInfo(path);
            reader.GetComicInfo(path);

            Mocker.GetMock<IComicArchiveService>().Verify(s => s.ReadEntries(path, It.IsAny<IReadOnlyCollection<string>>()), Times.Exactly(2));
        }

        [Test]
        public void should_sample_archive_pages_once_per_file_version()
        {
            var path = GivenArchive();
            var reader = Mocker.Resolve<ComicFileInfoReader>();

            reader.GetComicInfo(path);
            reader.GetComicInfo(path);

            Mocker.GetMock<IComicArchiveService>().Verify(s => s.ReadEntries(path, It.IsAny<IReadOnlyCollection<string>>()), Times.Once());
        }

        [Test]
        public void should_sample_archive_pages_again_after_file_changed()
        {
            var path = GivenArchive();
            var reader = Mocker.Resolve<ComicFileInfoReader>();

            reader.GetComicInfo(path);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize(path)).Returns(2000);
            reader.GetComicInfo(path);

            Mocker.GetMock<IComicArchiveService>().Verify(s => s.ReadEntries(path, It.IsAny<IReadOnlyCollection<string>>()), Times.Exactly(2));
        }

        [Test]
        public void should_return_independent_copies_of_cached_comic_info()
        {
            var path = GivenArchive();
            var reader = Mocker.Resolve<ComicFileInfoReader>();

            reader.GetComicInfo(path).Series = "Changed";

            reader.GetComicInfo(path).Series.Should().Be("Saga");
        }

        [Test]
        public void should_open_pdf_once_per_import()
        {
            var path = GetTempFilePath() + ".pdf";
            File.WriteAllBytes(path, TestBooks.Pdf("/Title (Saga) /Author (Brian K. Vaughan)", null));

            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns(() => new FileStream(path, FileMode.Open, FileAccess.Read));

            ImportFile(path);

            Mocker.GetMock<IDiskProvider>().Verify(s => s.OpenReadStream(path), Times.Once());
        }

        [Test]
        public void should_treat_evidence_as_current_until_file_changes()
        {
            var path = GivenArchive();
            var evidence = Subject.Read(path);

            Subject.IsCurrent(evidence).Should().BeTrue();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(path)).Returns(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

            Subject.IsCurrent(evidence).Should().BeFalse();
        }
    }
}
