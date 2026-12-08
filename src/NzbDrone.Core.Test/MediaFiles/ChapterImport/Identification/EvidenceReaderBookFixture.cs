using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class EvidenceReaderBookFixture : CoreTest<EvidenceReader>
    {
        private string _folder;

        [SetUp]
        public void Setup()
        {
            _folder = @"C:\Downloads\Series Title".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(d => d.FileExists(It.IsAny<string>()))
                  .Returns(true);
        }

        private string GivenFile(string name)
        {
            return Path.Combine(_folder, name);
        }

        private FileStream GivenStream()
        {
            var temp = GetTempFilePath();
            File.WriteAllBytes(temp, new byte[10]);

            return new FileStream(temp, FileMode.Open, FileAccess.Read);
        }

        [Test]
        public void should_read_book_metadata()
        {
            var path = GivenFile("Book.epub");

            Mocker.GetMock<IComicBookReader>()
                  .Setup(r => r.Read(path, false))
                  .Returns(new ComicBookRead
                  {
                      Metadata = new BookMetadataModel
                      {
                          Title = "Volume Two",
                          Authors = new List<string> { "Writer One" },
                          Publisher = "Seven Oasis",
                          Year = 2014,
                          Isbn = "9781626920194",
                          Series = "Series Title",
                          SeriesIndex = "2",
                          PageCount = 190
                      }
                  });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("Series Title");
            evidence.SeriesTitleSource.Should().Be("Book metadata");
            evidence.WorkTitle.Should().Be("Volume Two");
            evidence.Number.Should().Be("2");
            evidence.Creators.Should().Equal("Writer One");
            evidence.Publisher.Should().Be("Seven Oasis");
            evidence.Year.Should().Be(2014);
            evidence.Isbns.Should().Equal("9781626920194");
            evidence.PageCount.Should().Be(190);
            evidence.Sources.Should().HaveFlag(EvidenceSources.Book);
        }

        [Test]
        public void should_not_use_book_title_as_series()
        {
            var path = GivenFile("Book.pdf");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(d => d.OpenReadStream(path))
                  .Returns(() => GivenStream());

            Mocker.GetMock<IComicPdfReader>()
                  .Setup(r => r.Read(path, false))
                  .Returns(new ComicPdfRead { Metadata = new BookMetadataModel { Title = "Series-Title by Leopard Thyme" } });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().BeNull();
            evidence.WorkTitle.Should().Be("Series-Title by Leopard Thyme");
        }

        [Test]
        public void should_read_comicinfo_sidecar_of_book_without_metadata()
        {
            var path = GivenFile("Series Title 001.pdf");

            Mocker.GetMock<IComicPdfReader>()
                  .Setup(r => r.Read(path, false))
                  .Returns(new ComicPdfRead { Metadata = new BookMetadataModel() });

            Mocker.GetMock<IComicArchiveMetadataReader>()
                  .Setup(s => s.ExtractSidecarComicInfo(path))
                  .Returns(new ComicInfoModel { Series = "Series Title", Number = "1" });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("Series Title");
            evidence.Number.Should().Be("1");
            evidence.Sources.Should().HaveFlag(EvidenceSources.Tags);
        }

        [Test]
        public void should_prefer_book_metadata_over_comicinfo_sidecar()
        {
            var path = GivenFile("Series Title 001.epub");

            Mocker.GetMock<IComicBookReader>()
                  .Setup(r => r.Read(path, false))
                  .Returns(new ComicBookRead { Metadata = new BookMetadataModel { Series = "Series Title", SeriesIndex = "1" } });

            Mocker.GetMock<IComicArchiveMetadataReader>()
                  .Setup(s => s.ExtractSidecarComicInfo(path))
                  .Returns(new ComicInfoModel { Series = "Sidecar", Number = "2" });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("Series Title");
            evidence.Number.Should().Be("1");
            Mocker.GetMock<IComicArchiveMetadataReader>().Verify(s => s.ExtractSidecarComicInfo(It.IsAny<string>()), Times.Never());
        }
    }
}
