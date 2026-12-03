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
            _folder = @"C:\Downloads\A Centaur's Life".AsOsAgnostic();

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
            var path = GivenFile("Centaur v01.cbz", new ComicMetadata
            {
                ComicInfo = new ComicInfoModel
                {
                    Series = "A Centaur's Life",
                    LocalizedSeries = "Centaur no Nayami",
                    Number = "1",
                    Volume = 1,
                    Title = "Volume One",
                    Year = 2013,
                    Month = 9,
                    Writer = "Kei Murayama",
                    Penciller = "Kei Murayama, Assistant",
                    Colorist = "Not Counted",
                    Publisher = "Seven Seas",
                    Imprint = "Ghost Ship",
                    LanguageISO = "en",
                    PageCount = 180,
                    GTIN = "1937867528",
                    Web = "https://mangadex.org/title/abc https://example.com/x"
                }
            });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("A Centaur's Life");
            evidence.AlternativeSeriesTitles.Should().Contain("Centaur no Nayami");
            evidence.Number.Should().Be("1");
            evidence.Volume.Should().Be(1);
            evidence.WorkTitle.Should().Be("Volume One");
            evidence.Year.Should().Be(2013);
            evidence.Month.Should().Be(9);
            evidence.Creators.Should().BeEquivalentTo("Kei Murayama", "Assistant");
            evidence.Publisher.Should().Be("Seven Seas");
            evidence.Imprint.Should().Be("Ghost Ship");
            evidence.Language.Should().Be("en");
            evidence.TagPageCount.Should().Be(180);
            evidence.PageCount.Should().Be(182);
            evidence.Isbns.Should().Equal("9781937867522");
            evidence.Links.Select(l => l.Url).Should().Equal("https://mangadex.org/title/abc", "https://example.com/x");
            evidence.Sources.Should().HaveFlag(EvidenceSources.Tags).And.HaveFlag(EvidenceSources.Ids).And.HaveFlag(EvidenceSources.Container);
            evidence.FolderTitle.Should().Be("A Centaur's Life");
        }

        [Test]
        public void should_prefer_metroninfo_evidence()
        {
            var metron = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Id = "123", Name = "Saga", StartYear = 2012, Language = "en" },
                Publisher = new MetronInfoPublisher { Name = "Image", Imprint = new MetronInfoResource { Value = "Image Comics" } },
                Number = "5",
                ISBN = "978-1-302-92899-5",
                CoverDate = new DateTime(2012, 11, 1),
                PageCount = 30
            };

            metron.Series.AlternativeNames.Add(new MetronInfoAlternativeName { Name = "Saga (2012)" });
            metron.Ids.Add(new MetronInfoId { Source = "Metron", Value = "999", IsPrimary = true });
            metron.Urls.Add(new MetronInfoUrl { Url = "https://metron.cloud/issue/999" });

            var path = GivenFile("Saga 005.cbz", new ComicMetadata { MetronInfo = metron, ComicInfo = new ComicInfoModel { Series = "Wrong" } });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("Saga");
            evidence.SeriesStartYear.Should().Be(2012);
            evidence.AlternativeSeriesTitles.Should().Contain("Saga (2012)");
            evidence.Number.Should().Be("5");
            evidence.Publisher.Should().Be("Image");
            evidence.Imprint.Should().Be("Image Comics");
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
            var path = GivenFile("Batman v03.cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Batman", Volume = volume, Number = number } });

            Subject.Read(path).Volume.Should().Be(expected);
        }

        [Test]
        public void should_read_unknown_comicinfo_date_as_missing()
        {
            var path = GivenFile("Saga v01.cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Saga", Year = -1, Month = -1 } });

            var evidence = Subject.Read(path);

            evidence.Year.Should().BeNull();
            evidence.Month.Should().BeNull();
        }

        [Test]
        public void should_not_read_metron_series_run_as_book_volume()
        {
            var metron = new MetronInfoModel { Series = new MetronInfoSeries { Name = "Batman", Volume = 3 }, Number = "2" };
            var path = GivenFile("Batman v02.cbz", new ComicMetadata { MetronInfo = metron });

            Subject.Read(path).Volume.Should().BeNull();
        }

        [Test]
        public void should_read_file_name_without_tags()
        {
            var evidence = Subject.Read(GivenFile("A Centaur's Life v01 (Digital) (danke-Empire).cbz"));

            evidence.HasTagSeries.Should().BeFalse();
            evidence.ParsedTitle.Should().Be("A Centaur's Life");
            evidence.HasFileNameTitle.Should().BeTrue();
            evidence.FileInfo.VolumeNumbers.Should().Equal(1);
            evidence.Sources.Should().HaveFlag(EvidenceSources.FileName).And.NotHaveFlag(EvidenceSources.Tags);
        }

        [Test]
        public void should_read_year_after_volume_as_release_year()
        {
            var evidence = Subject.Read(GivenFile("Demon Slayer - Kimetsu no Yaiba v01 (2018) (Digital) (danke-Empire).cbz"));

            evidence.Year.Should().Be(2018);
            evidence.ParsedYear.Should().BeNull();
        }

        [Test]
        public void should_keep_year_before_volume_as_series_year()
        {
            var evidence = Subject.Read(GivenFile("Saga (2012) v01 (Digital).cbz"));

            evidence.ParsedYear.Should().Be(2012);
            evidence.Year.Should().BeNull();
        }

        [Test]
        public void should_read_release_year_equal_to_series_year()
        {
            var evidence = Subject.Read(GivenFile("Saga (2012) v01 (2012) (Digital).cbz"));

            evidence.ParsedYear.Should().Be(2012);
            evidence.Year.Should().Be(2012);
        }

        [Test]
        public void should_ignore_year_with_non_ascii_digits()
        {
            var evidence = Subject.Read(GivenFile("Saga v01 (20٢٤) (Digital).cbz"));

            evidence.FileInfo.Should().NotBeNull();
            evidence.Year.Should().BeNull();
        }

        [Test]
        public void should_prefer_tag_year_over_file_name_year()
        {
            var path = GivenFile("Saga v01 (2013) (Digital).cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Saga", Year = 2012 } });

            Subject.Read(path).Year.Should().Be(2012);
        }

        [Test]
        public void should_parse_numberless_name_as_volume_title()
        {
            var evidence = Subject.Read(GivenFile("Spider-Man by Todd Mcfarlane - The Complete Collection (2021) (Digital) (danke-Empire).cbz"));

            evidence.FileInfo.Should().NotBeNull();
            evidence.ParsedTitle.Should().StartWith("Spider-Man by Todd Mcfarlane");
        }

        [Test]
        public void should_read_book_metadata()
        {
            var path = GivenFile("Book.epub");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(d => d.OpenReadStream(path))
                  .Returns(() => GivenStream());

            Mocker.GetMock<IEpubMetadataReader>()
                  .Setup(r => r.Read(It.IsAny<Stream>()))
                  .Returns(new BookMetadataModel
                  {
                      Title = "Volume Two",
                      Authors = new List<string> { "Writer One" },
                      Publisher = "Seven Seas",
                      Year = 2014,
                      Isbn = "9781626920194",
                      Series = "Monster Musume",
                      SeriesIndex = "2",
                      PageCount = 190
                  });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().Be("Monster Musume");
            evidence.WorkTitle.Should().Be("Volume Two");
            evidence.Number.Should().Be("2");
            evidence.Creators.Should().Equal("Writer One");
            evidence.Publisher.Should().Be("Seven Seas");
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
                  .Returns(new ComicPdfRead { Metadata = new BookMetadataModel { Title = "Spider-Man by Todd McFarlane" } });

            var evidence = Subject.Read(path);

            evidence.SeriesTitle.Should().BeNull();
            evidence.WorkTitle.Should().Be("Spider-Man by Todd McFarlane");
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
            var evidence = Subject.Read(Path.Combine(@"C:\Comics\.unsorted".AsOsAgnostic(), "Saga 001.cbz"));

            evidence.FolderTitle.Should().BeNull();
        }

        [Test]
        public void should_not_open_page_streams()
        {
            var path = GivenFile("Centaur v01.cbz", new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "A Centaur's Life" } });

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
            var path = Path.Combine(@"C:\Downloads\Kagurabachi".AsOsAgnostic(), "12.5.cbz");

            var evidence = Subject.Read(path);

            evidence.ParsedTitle.Should().NotBe("12.5");
            evidence.FileInfo.FullVolume.Should().BeFalse();
            evidence.HasFileNameTitle.Should().BeFalse();
        }

        [Test]
        public void should_not_take_numberless_file_title_from_folder()
        {
            var path = Path.Combine(@"C:\Downloads\One Piece v01".AsOsAgnostic(), "Look Back.cbz");

            var evidence = Subject.Read(path);

            evidence.ParsedTitle.Should().Be("Look Back");
        }
    }
}
