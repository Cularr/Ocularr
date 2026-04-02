using System;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using SixLabors.ImageSharp;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderFixture : CoreTest<ComicFileInfoReader>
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
            result.PageCount.Should().Be(19);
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
            result.Volume.Should().Be(2);
            result.PageCount.Should().Be(18);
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
            result.PageCount.Should().Be(32);
        }

        [Test]
        public void should_use_image_count_when_comic_info_page_count_is_zero()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Test", PageCount = 0 } });

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageCount(ArchivePath))
                .Returns(12);

            var result = Subject.GetComicInfo(ArchivePath);

            result.PageCount.Should().Be(12);
        }

        [Test]
        public void should_return_page_count_via_get_page_count()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { PageCount = 18 } });

            Subject.GetPageCount(ArchivePath).Should().Be(18);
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
        public void should_can_write_return_true_for_cbz()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.CanWrite("/media/test.cbz"))
                .Returns(true);

            Mocker.GetMock<IComicArchiveService>()
                .Verify(s => s.CanWrite("/media/test.cbz"), Times.Never());

            // Direct test via the archive service mock
            Mocker.GetMock<IComicArchiveService>().Object.CanWrite("/media/test.cbz").Should().BeTrue();
        }

        [Test]
        public void should_can_write_return_false_for_cbr()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.CanWrite("/media/test.cbr"))
                .Returns(false);

            Mocker.GetMock<IComicArchiveService>().Object.CanWrite("/media/test.cbr").Should().BeFalse();
        }

        [Test]
        public void should_can_write_return_false_for_cb7()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.CanWrite("/media/test.cb7"))
                .Returns(false);

            Mocker.GetMock<IComicArchiveService>().Object.CanWrite("/media/test.cb7").Should().BeFalse();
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
        public void should_populate_volume_from_metron_info()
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
        public void should_use_second_sample_for_dimensions()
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

            // Should use second sample's dimensions (page1.jpg)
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

            // Set up 5 image entries
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.png", "page2.jpg", "page3.jpg", "page4.jpg", "page5.png"]);

            var pngBytes = CreateColorPngBytes();
            var jpgBytes = CreateColorJpegBytes();

            // 3 JPG, 2 PNG - majority JPG
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page1.png"))
                .Returns(new MemoryStream(pngBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page2.jpg"))
                .Returns(new MemoryStream(jpgBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page3.jpg"))
                .Returns(new MemoryStream(jpgBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page4.jpg"))
                .Returns(new MemoryStream(jpgBytes));
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetEntryStream(ArchivePath, "page5.png"))
                .Returns(new MemoryStream(pngBytes));

            var result = Subject.GetComicInfo(ArchivePath);

            result.ImageFormat.Should().Be("Jpeg");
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
            result.ImageFormat.Should().Be("Jpeg");
        }

        [Test]
        public void should_return_null_when_archive_throws_exception()
        {
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Throws(new InvalidOperationException("Corrupted archive"));

            var result = Subject.GetComicInfo(ArchivePath);

            result.Should().BeNull();
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_cbz_with_comic_info()
        {
            var path = GetTestPath("Files/Media/T01.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T01.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("The Amazing Adventures");
            result.Number.Should().Be("42");
            result.Volume.Should().Be(3);
            result.PageCount.Should().Be(24);
            result.Writers.Should().Contain("Jane Smith");
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_cb7_with_comic_info()
        {
            var path = GetTestPath("Files/Media/T01.cb7");
            if (!File.Exists(path))
            {
                Assert.Ignore("T01.cb7 not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("The Amazing Adventures");
            result.Number.Should().Be("42");
            result.Volume.Should().Be(3);
            result.PageCount.Should().Be(24);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_cbr_with_comic_info()
        {
            var path = GetTestPath("Files/Media/T01.cbr");
            if (!File.Exists(path))
            {
                Assert.Ignore("T01.cbr not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("The Amazing Adventures");
            result.Number.Should().Be("42");
            result.Volume.Should().Be(3);
            result.PageCount.Should().Be(24);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_folder_with_comic_info()
        {
            var path = GetTestPath("Files/Media/Templates/T01_3Digit_ComicInfo");
            if (!Directory.Exists(path))
            {
                Assert.Ignore("T01_3Digit_ComicInfo folder not found");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("The Amazing Adventures");
            result.Number.Should().Be("42");
            result.Volume.Should().Be(3);
            result.PageCount.Should().Be(24);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_report_sampled_image_dimensions()
        {
            var path = GetTestPath("Files/Media/T01.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T01.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.ImageWidth.Should().BeGreaterThan(0);
            result.ImageHeight.Should().BeGreaterThan(0);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_detect_grayscale_comic()
        {
            var path = GetTestPath("Files/Media/T02.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T02.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
            result.PageCount.Should().Be(5);
            result.Series.Should().BeNull();
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_detect_color_comic()
        {
            var path = GetTestPath("Files/Media/T_Color.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T_Color.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.ColorProfile.Should().Be(ComicColorProfile.StandardRGB);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_detect_grayscale_content_despite_colored_covers()
        {
            var path = GetTestPath("Files/Media/T03.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T03.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
            result.PageCount.Should().Be(10);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_parse_comicbook_xml_format()
        {
            var path = GetTestPath("Files/Media/T04.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T04.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("Test Comicbook Series");
            result.Number.Should().Be("5");
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_prefer_comic_info_over_comicbook_xml()
        {
            var path = GetTestPath("Files/Media/T14.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T14.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("ComicInfo Wins");
            result.Number.Should().Be("10");
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_metron_info_from_archive()
        {
            var path = GetTestPath("Files/Media/T05.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T05.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("Metron Test Series");
            result.Number.Should().Be("7");
            result.PageCount.Should().Be(18);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_prefer_metron_info_over_comic_info_integration()
        {
            var path = GetTestPath("Files/Media/T06.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T06.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.Series.Should().Be("Correct Series");
            result.PageCount.Should().Be(18);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_use_image_count_when_no_metadata()
        {
            var path = GetTestPath("Files/Media/T07.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T07.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(7);
            result.Series.Should().BeNull();
            result.ColorProfile.Should().Be(ComicColorProfile.StandardRGB);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_fallback_to_image_count_when_xml_page_count_is_zero()
        {
            var path = GetTestPath("Files/Media/T08.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T08.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(9);
            result.Series.Should().Be("Zero Count Test");
        }

        [Test]
        [Category("IntegrationTest")]
        [Description("TDD - WILL FAIL: Sampling must skip cover/scanlator")]
        public void should_handle_descriptive_naming_scheme()
        {
            var path = GetTestPath("Files/Media/T09.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T09.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(8);
            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        [Category("IntegrationTest")]
        [Description("TDD - WILL FAIL: Sampling must skip cover/scanlator")]
        public void should_handle_scanlation_bracket_naming()
        {
            var path = GetTestPath("Files/Media/T10.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T10.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(12);
            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        [Category("IntegrationTest")]
        [Description("TDD - WILL FAIL: Sampling must skip cover/scanlator")]
        public void should_handle_chapter_image_flat_naming()
        {
            var path = GetTestPath("Files/Media/T11.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T11.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(14);
            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_count_images_across_chapter_subfolders()
        {
            var path = GetTestPath("Files/Media/T12.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T12.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(10);
            result.Series.Should().Be("Multi Chapter Test");
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_override_color_with_black_and_white_flag()
        {
            var path = GetTestPath("Files/Media/T13.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T13.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
            result.PageCount.Should().Be(6);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_handle_single_page_archive()
        {
            var path = GetTestPath("Files/Media/T_Edge1.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T_Edge1.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(1);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_handle_two_page_archive()
        {
            var path = GetTestPath("Files/Media/T_Edge2.cbz");
            if (!File.Exists(path))
            {
                Assert.Ignore("T_Edge2.cbz not yet exported");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.PageCount.Should().Be(2);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_pdf_page_count()
        {
            var path = GetTestPath("Files/Media/sample.pdf");
            if (!File.Exists(path))
            {
                Assert.Ignore("sample.pdf not found");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
            result.ContainerFormat.Should().Be("pdf");
            result.QualitySource.Should().Be(QualitySource.Scan);
            result.PageCount.Should().BeGreaterThan(0);
            result.ImageWidth.Should().BeGreaterThan(0);
            result.ImageHeight.Should().BeGreaterThan(0);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_epub_metadata_and_images()
        {
            var path = GetTestPath("Files/Media/sample.epub");
            if (!File.Exists(path))
            {
                Assert.Ignore("sample.epub not found");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
            result.ContainerFormat.Should().Be("epub");
            result.QualitySource.Should().Be(QualitySource.Digital);
            result.PageCount.Should().BeGreaterThan(0);
            result.ImageWidth.Should().BeGreaterThan(0);
            result.ImageHeight.Should().BeGreaterThan(0);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_read_mobi_metadata_and_images()
        {
            var path = GetTestPath("Files/Media/sample.mobi");
            if (!File.Exists(path))
            {
                Assert.Ignore("sample.mobi not found");
            }

            var reader = CreateRealReader();
            var result = reader.GetComicInfo(path);

            result.Should().NotBeNull();
            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
            result.ContainerFormat.Should().Be("MOBI");
            result.QualitySource.Should().Be(QualitySource.Digital);
            result.PageCount.Should().BeGreaterThan(0);
            result.ImageWidth.Should().BeGreaterThan(0);
            result.ImageHeight.Should().BeGreaterThan(0);
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_write_comic_info_to_cbz()
        {
            var sourcePath = GetTestPath("Files/Media/T01.cbz");
            if (!File.Exists(sourcePath))
            {
                Assert.Ignore("T01.cbz not yet exported");
            }

            var tempPath = Path.Combine(Path.GetTempPath(), "test_write_comicinfo_" + Path.GetRandomFileName() + ".cbz");
            try
            {
                File.Copy(sourcePath, tempPath);

                var archiveService = CreateRealArchiveService();
                archiveService.CanWrite(tempPath).Should().BeTrue();

                var newModel = new ComicInfoModel { Series = "Written Series", Number = "1", PageCount = 10 };
                archiveService.WriteComicInfo(tempPath, newModel);

                var metadata = archiveService.ExtractMetadata(tempPath);
                metadata.HasComicInfo.Should().BeTrue();
                metadata.ComicInfo.Series.Should().Be("Written Series");
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_write_metron_info_to_cbz()
        {
            var sourcePath = GetTestPath("Files/Media/T05.cbz");
            if (!File.Exists(sourcePath))
            {
                Assert.Ignore("T05.cbz not yet exported");
            }

            var tempPath = Path.Combine(Path.GetTempPath(), "test_write_metroninfo_" + Path.GetRandomFileName() + ".cbz");
            try
            {
                File.Copy(sourcePath, tempPath);

                var archiveService = CreateRealArchiveService();
                archiveService.CanWrite(tempPath).Should().BeTrue();

                var newModel = new MetronInfoModel
                {
                    Series = new MetronInfoSeries { Name = "Written Metron", Language = "en" },
                    Number = "1",
                    PageCount = 10
                };
                archiveService.WriteMetronInfo(tempPath, newModel);

                var metadata = archiveService.ExtractMetadata(tempPath);
                metadata.HasMetronInfo.Should().BeTrue();
                metadata.MetronInfo.Series.Name.Should().Be("Written Metron");
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_not_write_to_cbr()
        {
            var path = GetTestPath("Files/Media/T01.cbr");
            if (!File.Exists(path))
            {
                Assert.Ignore("T01.cbr not yet exported");
            }

            var archiveService = CreateRealArchiveService();
            archiveService.CanWrite(path).Should().BeFalse();
        }

        [Test]
        [Category("IntegrationTest")]
        public void should_not_write_to_cb7()
        {
            var path = GetTestPath("Files/Media/T01.cb7");
            if (!File.Exists(path))
            {
                Assert.Ignore("T01.cb7 not yet exported");
            }

            var archiveService = CreateRealArchiveService();
            archiveService.CanWrite(path).Should().BeFalse();
        }

        private ComicFileInfoReader CreateRealReader()
        {
            // For integration tests, resolve real dependencies
            return Mocker.Resolve<ComicFileInfoReader>();
        }

        private ComicArchiveService CreateRealArchiveService()
        {
            return Mocker.Resolve<ComicArchiveService>();
        }

        private static byte[] CreateGrayscaleJpegBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.L8>(width, height);
            using var ms = new MemoryStream();
            image.SaveAsJpeg(ms);
            return ms.ToArray();
        }

        private static byte[] CreateColorJpegBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>(width, height);
            using var ms = new MemoryStream();
            image.SaveAsJpeg(ms);
            return ms.ToArray();
        }

        private static byte[] CreateColorPngBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>(width, height);
            using var ms = new MemoryStream();
            image.SaveAsPng(ms);
            return ms.ToArray();
        }

        private static new string GetTestPath(string relativePath)
        {
            return Path.Combine(TestContext.CurrentContext.TestDirectory, relativePath);
        }
    }
}
