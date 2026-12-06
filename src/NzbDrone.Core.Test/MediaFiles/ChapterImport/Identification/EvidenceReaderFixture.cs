using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class EvidenceReaderFixture : CoreTest<EvidenceReader>
    {
        private string _folder;

        [SetUp]
        public void Setup()
        {
            _folder = @"C:\Downloads\A Series Title's Life".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(d => d.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IComicArchiveMetadataReader>()
                  .Setup(s => s.ExtractMetadata(It.IsAny<string>()))
                  .Returns(new ComicMetadata());

            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.GetImageEntries(It.IsAny<string>()))
                  .Returns(Enumerable.Range(1, 182).Select(i => $"{i:D3}.jpg").ToList());

            Mocker.GetMock<ILibraryIdReader>()
                  .Setup(s => s.ReadSidecars(It.IsAny<string>()))
                  .Returns(new List<ExternalLink>());
        }

        private string GivenFile(string name, ComicMetadata metadata = null)
        {
            var path = Path.Combine(_folder, name);

            if (metadata != null)
            {
                Mocker.GetMock<IComicArchiveMetadataReader>()
                      .Setup(s => s.ExtractMetadata(path))
                      .Returns(metadata);
            }

            return path;
        }

        private FileStream GivenStream()
        {
            var temp = GetTempFilePath();
            File.WriteAllBytes(temp, new byte[10]);

            return new FileStream(temp, FileMode.Open, FileAccess.Read);
        }

        [Test]
        public void should_read_comicinfo_evidence()
        {
            var path = GivenFile("Series Title v01.cbz", new ComicMetadata
            {
                ComicInfo = new ComicInfoModel
                {
                    Series = "A Series Title's Life",
                    LocalizedSeries = "Alternate Title",
                    Number = "1",
                    Volume = 1,
                    Title = "Volume One",
                    Year = 2013,
                    Month = 9,
                    Writer = "Silk Lily",
                    Penciller = "Silk Lily, Assistant",
                    Colorist = "Not Counted",
                    Publisher = "Seven Oasis",
                    Imprint = "Bag Backpack",
                    LanguageISO = "en",
                    PageCount = 180,
                    GTIN = "1937867528",
                    Web = "https://mangadex.org/title/abc https://example.com/x"
                }
            });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("A Series Title's Life");
            evidence.AlternativeSeriesTitles.Should().Contain("Alternate Title");
            evidence.Number.Should().Be("1");
            evidence.Volume.Should().Be(1);
            evidence.WorkTitle.Should().Be("Volume One");
            evidence.Year.Should().Be(2013);
            evidence.Month.Should().Be(9);
            evidence.Creators.Should().BeEquivalentTo("Silk Lily", "Assistant");
            evidence.Publisher.Should().Be("Seven Oasis");
            evidence.Imprint.Should().Be("Bag Backpack");
            evidence.Language.Should().Be("en");
            evidence.TagPageCount.Should().Be(180);
            evidence.PageCount.Should().Be(182);
            evidence.Isbns.Should().Equal("9781937867522");
            evidence.Links.Select(l => l.Url).Should().Equal("https://mangadex.org/title/abc", "https://example.com/x");
            evidence.Sources.Should().HaveFlag(EvidenceSources.Tags).And.HaveFlag(EvidenceSources.Ids).And.HaveFlag(EvidenceSources.Container);
            evidence.FolderTitle.Should().Be("A Series Title's Life");
        }

        [Test]
        public void should_prefer_metroninfo_evidence()
        {
            var metron = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Id = "123", Name = "Series Title", StartYear = 2012, Language = "en" },
                Publisher = new MetronInfoPublisher { Name = "Carpet", Imprint = new MetronInfoResource { Value = "Carpet Comics" } },
                Number = "5",
                ISBN = "978-1-302-92899-5",
                CoverDate = new DateTime(2012, 11, 1),
                PageCount = 30
            };

            metron.Series.AlternativeNames.Add(new MetronInfoAlternativeName { Name = "Alternate Title (2012)" });
            metron.Ids.Add(new MetronInfoId { Source = "Metron", Value = "999", IsPrimary = true });
            metron.Urls.Add(new MetronInfoUrl { Url = "https://metron.cloud/issue/999" });

            var path = GivenFile("Series Title 005.cbz", new ComicMetadata { MetronInfo = metron, ComicInfo = new ComicInfoModel { Series = "Wrong" } });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("Series Title");
            evidence.SeriesStartYear.Should().Be(2012);
            evidence.AlternativeSeriesTitles.Should().Contain("Alternate Title (2012)");
            evidence.Number.Should().Be("5");
            evidence.Publisher.Should().Be("Carpet");
            evidence.Imprint.Should().Be("Carpet Comics");
            evidence.Year.Should().Be(2012);
            evidence.Isbns.Should().Equal("9781302928995");
            evidence.Links.Should().Contain(l => l.Name == "Metron" && l.ExternalId == "123");
            evidence.Links.Should().Contain(l => l.Url == "https://metron.cloud/issue/999");
        }

        [TestCase(3, null, 3)]
        [TestCase(2016, null, null)]
        [TestCase(1, "5", null)]
        public void should_read_comicinfo_volume_only_as_book_volume(int volume, string number, int? expected)
        {
            var path = GivenFile("Series Title v03.cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", Volume = volume, Number = number } });

            Subject.Read(path).Volume.Should().Be(expected);
        }

        [Test]
        public void should_read_unknown_comicinfo_date_as_missing()
        {
            var path = GivenFile("Series Title v01.cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", Year = -1, Month = -1 } });

            var evidence = Subject.Read(path);

            evidence.Year.Should().BeNull();
            evidence.Month.Should().BeNull();
        }

        [Test]
        public void should_not_read_metron_series_run_as_book_volume()
        {
            var metron = new MetronInfoModel { Series = new MetronInfoSeries { Name = "Series Title", Volume = 3 }, Number = "2" };
            var path = GivenFile("Series Title v02.cbz", new ComicMetadata { MetronInfo = metron });

            Subject.Read(path).Volume.Should().BeNull();
        }

        [Test]
        public void should_read_file_name_without_tags()
        {
            var evidence = Subject.Read(GivenFile("A Series Title's Life v01 (Digital) (danke-Empire).cbz"));

            evidence.HasTagSeries.Should().BeFalse();
            evidence.ParsedTitle.Should().Be("A Series Title's Life");
            evidence.HasFileNameTitle.Should().BeTrue();
            evidence.FileInfo.VolumeNumbers.Should().Equal(1);
            evidence.Sources.Should().HaveFlag(EvidenceSources.FileName).And.NotHaveFlag(EvidenceSources.Tags);
        }

        [Test]
        public void should_read_year_after_volume_as_release_year()
        {
            var evidence = Subject.Read(GivenFile("Series Title - Alternate Title v01 (2018) (Digital) (danke-Empire).cbz"));

            evidence.Year.Should().Be(2018);
            evidence.ParsedYear.Should().BeNull();
        }

        [Test]
        public void should_keep_year_before_volume_as_series_year()
        {
            var evidence = Subject.Read(GivenFile("Series Title (2012) v01 (Digital).cbz"));

            evidence.ParsedYear.Should().Be(2012);
            evidence.Year.Should().BeNull();
        }

        [Test]
        public void should_read_release_year_equal_to_series_year()
        {
            var evidence = Subject.Read(GivenFile("Series Title (2012) v01 (2012) (Digital).cbz"));

            evidence.ParsedYear.Should().Be(2012);
            evidence.Year.Should().Be(2012);
        }

        [Test]
        public void should_ignore_year_with_non_ascii_digits()
        {
            var evidence = Subject.Read(GivenFile("Series Title v01 (20٢٤) (Digital).cbz"));

            evidence.FileInfo.Should().NotBeNull();
            evidence.Year.Should().BeNull();
        }

        [Test]
        public void should_prefer_tag_year_over_file_name_year()
        {
            var path = GivenFile("Series Title v01 (2013) (Digital).cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", Year = 2012 } });

            Subject.Read(path).Year.Should().Be(2012);
        }

        [Test]
        public void should_parse_numberless_name_as_volume_title()
        {
            var evidence = Subject.Read(GivenFile("Series-Title by Leopard Thyme - The Complete Collection (2021) (Digital) (danke-Empire).cbz"));

            evidence.FileInfo.Should().NotBeNull();
            evidence.ParsedTitle.Should().StartWith("Series-Title by Leopard Thyme");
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
        public void should_cap_tag_values()
        {
            var path = GivenFile("Long 01.cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = new string('a', 5000) } });

            Subject.Read(path).SeriesTitle.Length.Should().BeLessOrEqualTo(LocalWorkEvidence.MaxValueLength);
        }

        [Test]
        public void should_read_folder_sidecar_links_once_per_folder()
        {
            Mocker.GetMock<ILibraryIdReader>()
                  .Setup(s => s.ReadSidecars(_folder))
                  .Returns(new List<ExternalLink> { new ExternalLink { Name = "ComicVine", ExternalId = "4050-1" } });

            var evidence = Subject.Read(new[] { GivenFile("A 01.cbz"), GivenFile("A 02.cbz") });

            evidence.Should().HaveCount(2);
            evidence.Should().OnlyContain(e => e.FolderLinks.Single().ExternalId == "4050-1");
            Mocker.GetMock<ILibraryIdReader>().Verify(s => s.ReadSidecars(_folder), Times.Once());
        }

        [Test]
        public void should_not_use_reserved_folder_as_folder_title()
        {
            var evidence = Subject.Read(Path.Combine(@"C:\Comics\.unsorted".AsOsAgnostic(), "Series Title 001.cbz"));

            evidence.FolderTitle.Should().BeNull();
        }

        [Test]
        public void should_not_open_page_streams()
        {
            var path = GivenFile("Series Title v01.cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "A Series Title's Life" } });

            Subject.Read(path);

            Mocker.GetMock<IComicArchiveService>().Verify(s => s.ReadEntries(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<string>>()), Times.Never());
            Mocker.GetMock<IComicFileInfoReader>().Verify(s => s.GetComicInfo(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_read_sidecars_once_per_folder_under_contention()
        {
            Mocker.GetMock<ILibraryIdReader>()
                  .Setup(s => s.ReadSidecars(_folder))
                  .Returns(() =>
                  {
                      System.Threading.Thread.Sleep(50);
                      return new List<ExternalLink>();
                  });

            Subject.Read(Enumerable.Range(1, 8).Select(i => GivenFile($"A {i:D2}.cbz")).ToList());

            Mocker.GetMock<ILibraryIdReader>().Verify(s => s.ReadSidecars(_folder), Times.Once());
        }

        [Test]
        public void should_not_take_fractional_chapter_as_title()
        {
            var path = Path.Combine(@"C:\Downloads\Series Title".AsOsAgnostic(), "12.5.cbz");

            var evidence = Subject.Read(path);

            evidence.ParsedTitle.Should().NotBe("12.5");
            evidence.FileInfo.FullVolume.Should().BeFalse();
            evidence.HasFileNameTitle.Should().BeFalse();
        }

        [Test]
        public void should_not_take_numberless_file_title_from_folder()
        {
            var path = Path.Combine(@"C:\Downloads\Series Title v01".AsOsAgnostic(), "Other Series.cbz");

            var evidence = Subject.Read(path);

            evidence.ParsedTitle.Should().Be("Other Series");
        }
    }
}
