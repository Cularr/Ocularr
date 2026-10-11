using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderUnitFixture : CoreTest<ComicFileInfoReader>
    {
        private const string ArchivePath = "/media/manga/chapter.cbz";

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FileExists(ArchivePath))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FolderExists(ArchivePath))
                .Returns(false);

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns([]);
        }

        [Test]
        public void should_throw_when_file_and_folder_do_not_exist()
        {
            const string missing = "/media/missing.cbz";

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FileExists(missing))
                .Returns(false);

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FolderExists(missing))
                .Returns(false);

            var act = () => Subject.GetComicInfo(missing);

            act.Should().Throw<FileNotFoundException>();
        }

        [Test]
        public void should_populate_all_fields_from_comic_info()
        {
            var comicInfo = new ComicInfoModel
            {
                Series = "One Piece",
                Title = "Luffy vs Kaido",
                Number = "1050",
                Volume = 105,
                Publisher = "Shueisha",
                LanguageISO = "ja",
                PageCount = 19,
                Writer = "Eiichiro Oda",
                Manga = "YesAndRightToLeft",
                AgeRating = "Teen",
                StoryArc = "Wano Country",
                Format = "retail",
                ScanInformation = "digital",
                Penciller = "Eiichiro Oda",
                Inker = "Eiichiro Oda",
                Colorist = "Color Team",
                Letterer = "Letter Team",
                CoverArtist = "Eiichiro Oda",
                Translator = "Stephen Paul"
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Should().NotBeNull();
            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
            result.ContainerFormat.Should().Be("cbz");
            result.Series.Should().Be("One Piece");
            result.Title.Should().Be("Luffy vs Kaido");
            result.Number.Should().Be("1050");
            result.Volume.Should().Be(105);
            result.Publisher.Should().Be("Shueisha");
            result.LanguageISO.Should().Be("ja");
            result.PageCount.Should().Be(0);
            result.Writers.Should().Be("Eiichiro Oda");
            result.IsRightToLeft.Should().BeTrue();
            result.ContentRating.Should().Be("Teen");
            result.StoryArc.Should().Be("Wano Country");
            result.ScanInformation.Should().Be("digital");
            result.Pencillers.Should().Be("Eiichiro Oda");
            result.Inkers.Should().Be("Eiichiro Oda");
            result.Colorists.Should().Be("Color Team");
            result.Letterers.Should().Be("Letter Team");
            result.CoverArtists.Should().Be("Eiichiro Oda");
            result.Translators.Should().Be("Stephen Paul");
            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_populate_fields_from_metron_info()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "7",
                PageCount = 18,
                Series = new MetronInfoSeries { Name = "Metron Test Series", Language = "en", Volume = 2, Format = MetronSeriesFormat.GraphicNovel },
                Publisher = new MetronInfoPublisher { Name = "Stellar Comics" },
                AgeRating = MetronAgeRating.Mature,
                MangaVolume = "1",
                Stories = [new MetronInfoStory { Title = "Opening Story" }],
                Arcs =
                [
                    new MetronInfoArc { Name = "Civil War", Number = 1 },
                    new MetronInfoArc { Name = "Aftermath", Number = 2 }
                ],
                Credits =
                [
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "John Writer" },
                        Roles = [new MetronInfoRole { Name = MetronRoleValues.Writer }]
                    },
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Jane Artist" },
                        Roles = [new MetronInfoRole { Name = MetronRoleValues.Penciller }]
                    },
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Bob Inker" },
                        Roles = [new MetronInfoRole { Name = MetronRoleValues.Inker }]
                    },
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Carol Color" },
                        Roles = [new MetronInfoRole { Name = MetronRoleValues.Colorist }]
                    },
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Dave Letter" },
                        Roles = [new MetronInfoRole { Name = MetronRoleValues.Letterer }]
                    },
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Eve Cover" },
                        Roles = [new MetronInfoRole { Name = MetronRoleValues.Cover }]
                    },
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Frank Trans" },
                        Roles = [new MetronInfoRole { Name = MetronRoleValues.Translator }]
                    }
                ]
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Should().NotBeNull();
            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
            result.ContainerFormat.Should().Be("cbz");
            result.Series.Should().Be("Metron Test Series");
            result.Title.Should().Be("Opening Story");
            result.Number.Should().Be("7");
            result.Volume.Should().Be(1);
            result.PageCount.Should().Be(0);
            result.Publisher.Should().Be("Stellar Comics");
            result.LanguageISO.Should().Be("en");
            result.ContentRating.Should().Be("Mature 17+");
            result.StoryArc.Should().Be("Civil War, Aftermath");
            result.IsRightToLeft.Should().BeTrue();
            result.Writers.Should().Be("John Writer");
            result.Pencillers.Should().Be("Jane Artist");
            result.Inkers.Should().Be("Bob Inker");
            result.Colorists.Should().Be("Carol Color");
            result.Letterers.Should().Be("Dave Letter");
            result.CoverArtists.Should().Be("Eve Cover");
            result.Translators.Should().Be("Frank Trans");
            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_prefer_metron_info_over_comic_info()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "5",
                PageCount = 32,
                Series = new MetronInfoSeries { Name = "Correct Series", Language = "ja" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata
                {
                    ComicInfo = new ComicInfoModel { Series = "Wrong Series", Number = "99", PageCount = 10 },
                    MetronInfo = metronInfo
                });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Series.Should().Be("Correct Series");
            result.Number.Should().Be("5");
            result.PageCount.Should().Be(0);
        }

        [TestCase(0)]
        [TestCase(30)]
        public void should_count_image_entries_instead_of_embedded_page_count(int declared)
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata
                {
                    ComicInfo = new ComicInfoModel { Series = "Test", PageCount = declared },
                    MetronInfo = new MetronInfoModel { PageCount = declared }
                });

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(Enumerable.Range(1, 12).Select(i => $"{i:000}.jpg").ToList());

            var result = Subject.GetComicInfo(ArchivePath);

            result.PageCount.Should().Be(12);
        }

        [Test]
        public void should_return_page_count_via_get_page_count()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { PageCount = 18 } });

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(new List<string> { "001.jpg" });

            Subject.GetPageCount(ArchivePath).Should().Be(1);
        }

        [Test]
        public void should_override_color_profile_when_black_and_white_flag_set()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { BlackAndWhite = "Yes" } });

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_detect_digital_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "digital" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Digital);
        }

        [Test]
        public void should_detect_webrip_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "webrip" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.WebRip);
        }

        [Test]
        public void should_detect_web_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "web" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.WebRip);
        }

        [Test]
        public void should_detect_retail_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "retail" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_master_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "master" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Master);
        }

        [Test]
        public void should_detect_hybrid_quality_source()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", Format = "hybrid" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Hybrid);
        }

        [Test]
        public void should_detect_scan_quality_source_from_scan_information()
        {
            var comicInfo = new ComicInfoModel { Series = "Test", ScanInformation = "300dpi scan" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Scan);
        }

        [Test]
        public void should_return_unknown_quality_source_when_no_format_or_scan_info()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Unknown);
        }

        [TestCase(MetronAgeRating.Unknown, null)]
        [TestCase(MetronAgeRating.Everyone, "Everyone")]
        [TestCase(MetronAgeRating.Teen, "Teen")]
        [TestCase(MetronAgeRating.TeenPlus, "Teen Plus")]
        [TestCase(MetronAgeRating.Mature, "Mature 17+")]
        [TestCase(MetronAgeRating.Explicit, "Explicit")]
        [TestCase(MetronAgeRating.Adult, "Adults Only 18+")]
        public void should_format_metron_age_rating(MetronAgeRating rating, string expected)
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test" },
                AgeRating = rating
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.ContentRating.Should().Be(expected);
        }

        [Test]
        public void should_detect_quality_source_from_metron_series_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = MetronSeriesFormat.DigitalChapter }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Digital);
        }

        [TestCase(MetronSeriesFormat.Annual)]
        [TestCase(MetronSeriesFormat.LimitedSeries)]
        [TestCase(MetronSeriesFormat.OneShot)]
        [TestCase(MetronSeriesFormat.SingleIssue)]
        public void should_return_unknown_quality_source_for_non_mapped_metron_formats(string format)
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = format }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Unknown);
        }

        [Test]
        public void should_detect_quality_source_from_metron_digital_chapter_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Digital Chapter" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Digital);
        }

        [Test]
        public void should_detect_quality_source_from_metron_graphic_novel_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Graphic Novel" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_quality_source_from_metron_hardcover_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Hardcover" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_quality_source_from_metron_omnibus_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Omnibus" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_detect_quality_source_from_metron_trade_paperback_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Trade Paperback" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Retail);
        }

        [Test]
        public void should_return_unknown_quality_source_for_unrecognized_metron_format()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Format = "Single Issue" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.QualitySource.Should().Be(QualitySource.Unknown);
        }

        // ── Fields Never Asserted Tests ─────────────────────────────────

        [Test]
        public void should_populate_schema_revision_from_comic_info()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
        }

        [Test]
        public void should_populate_container_format_from_archive()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.ContainerFormat.Should().NotBeNullOrEmpty();
        }

        [Test]
        public void should_populate_title_from_comic_info()
        {
            var comicInfo = new ComicInfoModel
            {
                Series = "Test Series",
                Title = "The First Chapter"
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Title.Should().Be("The First Chapter");
        }

        [Test]
        public void should_populate_title_from_metron_info_first_story()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test" },
                Stories =
                [
                    new MetronInfoStory { Title = "First Story Title" },
                    new MetronInfoStory { Title = "Second Story Title" }
                ]
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Title.Should().Be("First Story Title");
        }

        [Test]
        public void should_fall_back_to_series_volume_without_manga_volume()
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "1",
                PageCount = 10,
                Series = new MetronInfoSeries { Name = "Test", Volume = 3 }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Volume.Should().Be(3);
            result.Number.Should().Be("1");
        }

        [TestCase("4", 4)]
        [TestCase("3-5", 3)]
        public void should_populate_volume_from_metron_manga_volume(string mangaVolume, int volume)
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "12",
                MangaVolume = mangaVolume,
                Series = new MetronInfoSeries { Name = "Test" }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Volume.Should().Be(volume);
            result.Number.Should().Be("12");
        }

        [TestCase(MetronSeriesFormat.GraphicNovel)]
        [TestCase(MetronSeriesFormat.TradePaperback)]
        public void should_keep_number_of_collected_edition_as_number(string format)
        {
            var metronInfo = new MetronInfoModel
            {
                Number = "2",
                Series = new MetronInfoSeries { Name = "Test", Format = format }
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Volume.Should().BeNull();
            result.Number.Should().Be("2");
        }

        [Test]
        public void should_not_set_right_to_left_when_manga_is_no()
        {
            var comicInfo = new ComicInfoModel
            {
                Series = "Test",
                Manga = "No"
            };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsRightToLeft.Should().BeFalse();
        }

        // ── ProcessSamples Majority-Vote Logic Tests ────────────────────

        [Test]
        public void should_detect_grayscale_when_majority_of_samples_are_grayscale()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // Set up 5 image entries
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.jpg", "page2.jpg", "page3.jpg", "page4.jpg", "page5.jpg"]);

            // Create mock streams for images
            var grayBytes = CreateGrayscaleJpegBytes();
            var colorBytes = CreateColorJpegBytes();

            // 3 grayscale, 2 color - majority grayscale
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page1.jpg"))
                .Returns(new MemoryStream(grayBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page2.jpg"))
                .Returns(new MemoryStream(grayBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page3.jpg"))
                .Returns(new MemoryStream(grayBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page4.jpg"))
                .Returns(new MemoryStream(colorBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page5.jpg"))
                .Returns(new MemoryStream(colorBytes));

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_detect_color_when_majority_of_samples_are_color()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // Set up 5 image entries
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.jpg", "page2.jpg", "page3.jpg", "page4.jpg", "page5.jpg"]);

            var grayBytes = CreateGrayscaleJpegBytes();
            var colorBytes = CreateColorJpegBytes();

            // 3 color, 2 grayscale - majority color
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page1.jpg"))
                .Returns(new MemoryStream(colorBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page2.jpg"))
                .Returns(new MemoryStream(colorBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page3.jpg"))
                .Returns(new MemoryStream(colorBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page4.jpg"))
                .Returns(new MemoryStream(grayBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page5.jpg"))
                .Returns(new MemoryStream(grayBytes));

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.StandardRGB);
        }

        [Test]
        public void should_use_dimensions_from_the_majority_quality_tier()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // Set up 3 image entries (will sample first, middle, last)
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["cover.jpg", "page1.jpg", "page2.jpg"]);

            // First image is cover (different size: 600x900)
            var coverBytes = CreateColorJpegBytes(600, 900);

            // Second image is typical content page (800x1200)
            var pageBytes = CreateColorJpegBytes(800, 1200);

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "cover.jpg"))
                .Returns(new MemoryStream(coverBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page1.jpg"))
                .Returns(new MemoryStream(pageBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page2.jpg"))
                .Returns(new MemoryStream(pageBytes));

            var result = Subject.GetComicInfo(ArchivePath);

            // The two content pages outvote the differently sized cover.
            result.ImageWidth.Should().Be(800);
            result.ImageHeight.Should().Be(1200);
        }

        [Test]
        public void should_select_most_common_image_format()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // All three entries are sampled; two JPEGs form the majority.
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.png", "page2.jpg", "page3.jpg"]);

            var pngBytes = CreateColorPngBytes();
            var jpgBytes = CreateColorJpegBytes();

            // 2 JPG, 1 PNG - majority JPG
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page1.png"))
                .Returns(new MemoryStream(pngBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page2.jpg"))
                .Returns(new MemoryStream(jpgBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page3.jpg"))
                .Returns(new MemoryStream(jpgBytes));
            var result = Subject.GetComicInfo(ArchivePath);

            result.ImageFormat.Should().BeEquivalentTo("Jpeg");
        }

        [Test]
        public void should_use_first_valid_sample_dimensions_when_only_one_sample_is_readable()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.jpg", "page2.jpg", "page3.jpg"]);

            var pageBytes = CreateColorJpegBytes(640, 960);

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page1.jpg"))
                .Returns(new MemoryStream(pageBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page2.jpg"))
                .Throws(new InvalidOperationException("bad image stream"));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page3.jpg"))
                .Returns(new MemoryStream([1, 2, 3, 4]));

            var result = Subject.GetComicInfo(ArchivePath);

            result.ImageWidth.Should().Be(640);
            result.ImageHeight.Should().Be(960);
            result.ImageFormat.Should().BeEquivalentTo("Jpeg");
        }

        [Test]
        public void should_detect_webtoon_when_art_continues_across_pages()
        {
            GivenArchivePages(SliceStrip(800, 1500, 1650, 1800, 2000, 1450, 1700, 2100, 1550, 1900, 1600, 1750, 1500));

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeTrue();
            ComicPageLayout.GetTier(result.ImageHeight, result.ImageWidth, result.IsWebtoon).Should().Be(ResolutionTier.MQ);
        }

        [Test]
        public void should_detect_webtoon_when_first_and_last_pages_differ()
        {
            var pages = SliceStrip(800, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200);
            pages[0] = CreateColorJpegBytes(1600, 2400);
            pages[^1] = CreateColorJpegBytes(1000, 600);
            GivenArchivePages(pages);

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeTrue();
            result.ImageWidth.Should().Be(800);
        }

        [Test]
        public void should_detect_webtoon_when_pages_are_long_strips()
        {
            GivenArchivePages(SliceStrip(720, 9000, 9000, 9000));

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeTrue();
        }

        [Test]
        public void should_not_detect_webtoon_for_separate_manga_pages()
        {
            GivenArchivePages(Enumerable.Range(0, 40).Select(i => CreatePageBytes(1500, 2250, i % 2 == 0)).ToArray());

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeFalse();
            ComicPageLayout.GetTier(result.ImageHeight, result.ImageWidth, result.IsWebtoon).Should().Be(ResolutionTier.HQ);
        }

        [Test]
        public void should_not_detect_webtoon_for_manga_with_spreads()
        {
            GivenArchivePages(Enumerable.Range(0, 40).Select(i => CreatePageBytes(i % 5 == 0 ? 3000 : 1500, 2250, i % 2 == 0)).ToArray());

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeFalse();
        }

        [Test]
        public void should_sample_epub_images_in_reading_order()
        {
            var pages = SliceStrip(800, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200);
            var path = Path.Combine(TempFolder, "strip.epub");

            using (var epub = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                var spine = string.Concat(pages.Select((_, i) => $"<itemref idref=\"p{i}\"/>"));
                var manifest = string.Concat(pages.Select((_, i) => $"<item id=\"p{i}\" href=\"text/p{i}.xhtml\" media-type=\"application/xhtml+xml\"/>")) +
                               string.Concat(pages.Select((_, i) => $"<item id=\"i{i}\" href=\"images/i{i}.png\" media-type=\"image/png\"/>").Reverse());

                WriteEntry(epub, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
                WriteEntry(epub, "META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                WriteEntry(epub, "OEBPS/content.opf", $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"3.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"id\">strip</dc:identifier><dc:title>Strip</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"nav\" href=\"nav.xhtml\" media-type=\"application/xhtml+xml\" properties=\"nav\"/>{manifest}</manifest><spine>{spine}</spine></package>");

                WriteEntry(epub, "OEBPS/nav.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\"><head><title>Nav</title></head><body><nav epub:type=\"toc\"><ol><li><a href=\"text/p0.xhtml\">Start</a></li></ol></nav></body></html>");

                for (var i = 0; i < pages.Length; i++)
                {
                    WriteEntry(epub, $"OEBPS/text/p{i}.xhtml", $"<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>{i}</title></head><body><img src=\"../images/i{i}.png\"/></body></html>");
                    using var stream = epub.CreateEntry($"OEBPS/images/i{i}.png").Open();
                    stream.Write(pages[i]);
                }
            }

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(path)).Returns(new FileInfo(path).Length);

            var result = Subject.GetComicInfo(path);

            result.IsWebtoon.Should().BeTrue();
        }

        [Test]
        public void should_count_epub_pages_by_images_when_one_document_holds_several_pages()
        {
            var pages = Enumerable.Range(0, 4).Select(_ => CreatePageBytes(1500, 2250, false)).ToArray();
            var path = Path.Combine(TempFolder, "multi.epub");

            using (var epub = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                var manifest = "<item id=\"p0\" href=\"text/p0.xhtml\" media-type=\"application/xhtml+xml\"/>" +
                               string.Concat(pages.Select((_, i) => $"<item id=\"i{i}\" href=\"images/i{i}.png\" media-type=\"image/png\"/>"));

                WriteEntry(epub, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
                WriteEntry(epub, "META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                WriteEntry(epub, "OEBPS/content.opf", $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"3.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"id\">multi</dc:identifier><dc:title>Multi</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"nav\" href=\"nav.xhtml\" media-type=\"application/xhtml+xml\" properties=\"nav\"/>{manifest}</manifest><spine><itemref idref=\"p0\"/></spine></package>");
                WriteEntry(epub, "OEBPS/nav.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\"><head><title>Nav</title></head><body><nav epub:type=\"toc\"><ol><li><a href=\"text/p0.xhtml\">Start</a></li></ol></nav></body></html>");
                WriteEntry(epub, "OEBPS/text/p0.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>0</title></head><body>" + string.Concat(pages.Select((_, i) => $"<img src=\"../images/i{i}.png\"/>")) + "</body></html>");

                for (var i = 0; i < pages.Length; i++)
                {
                    using var stream = epub.CreateEntry($"OEBPS/images/i{i}.png").Open();
                    stream.Write(pages[i]);
                }
            }

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(path)).Returns(new FileInfo(path).Length);

            Subject.GetComicInfo(path).PageCount.Should().Be(4);
        }

        [Test]
        public void should_count_epub_pages_that_repeat_the_same_image()
        {
            var page = CreatePageBytes(1500, 2250, false);
            var path = Path.Combine(TempFolder, "repeat.epub");

            using (var epub = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                var spine = string.Concat(Enumerable.Range(0, 3).Select(i => $"<itemref idref=\"p{i}\"/>"));
                var manifest = string.Concat(Enumerable.Range(0, 3).Select(i => $"<item id=\"p{i}\" href=\"text/p{i}.xhtml\" media-type=\"application/xhtml+xml\"/>")) +
                               "<item id=\"i0\" href=\"images/page.png\" media-type=\"image/png\"/><item id=\"i1\" href=\"images/blank.png\" media-type=\"image/png\"/>";

                WriteEntry(epub, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
                WriteEntry(epub, "META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                WriteEntry(epub, "OEBPS/content.opf", $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"3.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"id\">repeat</dc:identifier><dc:title>Repeat</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"nav\" href=\"nav.xhtml\" media-type=\"application/xhtml+xml\" properties=\"nav\"/>{manifest}</manifest><spine>{spine}</spine></package>");
                WriteEntry(epub, "OEBPS/nav.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\"><head><title>Nav</title></head><body><nav epub:type=\"toc\"><ol><li><a href=\"text/p0.xhtml\">Start</a></li></ol></nav></body></html>");

                foreach (var (index, image) in new[] { (0, "page"), (1, "blank"), (2, "blank") })
                {
                    WriteEntry(epub, $"OEBPS/text/p{index}.xhtml", $"<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>{index}</title></head><body><img src=\"../images/{image}.png\"/></body></html>");
                }

                foreach (var image in new[] { "page", "blank" })
                {
                    using var stream = epub.CreateEntry($"OEBPS/images/{image}.png").Open();
                    stream.Write(page);
                }
            }

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(path)).Returns(new FileInfo(path).Length);

            Subject.GetComicInfo(path).PageCount.Should().Be(3);
        }

        private static void WriteEntry(ZipArchive archive, string name, string content, CompressionLevel level = CompressionLevel.Optimal)
        {
            using var writer = new StreamWriter(archive.CreateEntry(name, level).Open());
            writer.Write(content);
        }

        private void GivenArchivePages(params byte[][] pages)
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var entries = pages.Select((_, i) => $"page{i:000}.png").ToList();

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(entries);

            for (var i = 0; i < pages.Length; i++)
            {
                var bytes = pages[i];
                Mocker.GetMock<IComicArchiveService>()
                    .Setup(s => s.GetEntryStream(ArchivePath, entries[i]))
                    .Returns(() => new MemoryStream(bytes));
            }
        }

        private static byte[][] SliceStrip(int width, params int[] heights)
        {
            using var strip = new Image<Rgb24>(width, heights.Sum());
            strip.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);

                    for (var x = 0; x < row.Length; x++)
                    {
                        var shade = (byte)(x * 255 / width);
                        row[x] = new Rgb24(shade, shade, (byte)((y / 8) % 256));
                    }
                }
            });

            var top = 0;
            return heights.Select(height =>
            {
                using var page = strip.Clone(c => c.Crop(new Rectangle(0, top, width, height)));
                top += height;
                using var ms = new MemoryStream();
                page.SaveAsPng(ms);
                return ms.ToArray();
            }).ToArray();
        }

        private static byte[] CreatePageBytes(int width, int height, bool mirrored)
        {
            using var image = new Image<Rgb24>(width, height);
            image.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);

                    for (var x = 0; x < row.Length; x++)
                    {
                        var shade = (byte)(x * 255 / width);
                        row[x] = new Rgb24(mirrored ? (byte)(255 - shade) : shade, 0, 0);
                    }
                }
            });

            using var ms = new MemoryStream();
            image.SaveAsPng(ms);
            return ms.ToArray();
        }

        [Test]
        public void should_return_null_when_archive_throws_exception()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Throws(new InvalidOperationException("Corrupted archive"));

            var result = Subject.GetComicInfo(ArchivePath);

            result.Should().BeNull();
            ExceptionVerification.ExpectedErrors(1);
        }

        private static byte[] CreateGrayscaleJpegBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.L8>(width, height);
            using var ms = new MemoryStream();
            image.SaveAsJpeg(ms, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { ColorType = SixLabors.ImageSharp.Formats.Jpeg.JpegEncodingColor.Luminance });
            return ms.ToArray();
        }

        private static byte[] CreateColorJpegBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>(width, height, new SixLabors.ImageSharp.PixelFormats.Rgb24(220, 40, 80));
            using var ms = new MemoryStream();
            image.SaveAsJpeg(ms);
            return ms.ToArray();
        }

        private static byte[] CreateColorPngBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>(width, height, new SixLabors.ImageSharp.PixelFormats.Rgb24(220, 40, 80));
            using var ms = new MemoryStream();
            image.SaveAsPng(ms);
            return ms.ToArray();
        }
    }
}
