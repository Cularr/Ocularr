using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderUnitFixture : ComicFileInfoReaderFixtureBase
    {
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
                Series = "Series Title",
                Title = "Chapter Title",
                Number = "1050",
                Volume = 105,
                Publisher = "Condor",
                LanguageISO = "ja",
                PageCount = 19,
                Writer = "Crystal Pretzel",
                Manga = "YesAndRightToLeft",
                AgeRating = "Teen",
                StoryArc = "Story Arc Title",
                Format = "retail",
                ScanInformation = "digital",
                Penciller = "Crystal Pretzel",
                Inker = "Crystal Pretzel",
                Colorist = "Color Team",
                Letterer = "Letter Team",
                CoverArtist = "Crystal Pretzel",
                Translator = "Cedar Pine"
            };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Should().NotBeNull();
            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
            result.ContainerFormat.Should().Be("cbz");
            result.Series.Should().Be("Series Title");
            result.Title.Should().Be("Chapter Title");
            result.Number.Should().Be("1050");
            result.Volume.Should().Be(105);
            result.Publisher.Should().Be("Condor");
            result.LanguageISO.Should().Be("ja");
            result.PageCount.Should().Be(0);
            result.Writers.Should().Be("Crystal Pretzel");
            result.IsRightToLeft.Should().BeTrue();
            result.ContentRating.Should().Be("Teen");
            result.StoryArc.Should().Be("Story Arc Title");
            result.ScanInformation.Should().Be("digital");
            result.Pencillers.Should().Be("Crystal Pretzel");
            result.Inkers.Should().Be("Crystal Pretzel");
            result.Colorists.Should().Be("Color Team");
            result.Letterers.Should().Be("Letter Team");
            result.CoverArtists.Should().Be("Crystal Pretzel");
            result.Translators.Should().Be("Cedar Pine");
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
                Publisher = new MetronInfoPublisher { Name = "Lanternfish Comics" },
                AgeRating = MetronAgeRating.Mature,
                MangaVolume = "1",
                Stories = [new MetronInfoStory { Title = "Opening Story" }],
                Arcs =
                [
                    new MetronInfoArc { Name = "Volume Title", Number = 1 },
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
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
            result.Publisher.Should().Be("Lanternfish Comics");
            result.LanguageISO.Should().Be("en");
            result.ContentRating.Should().Be("Mature 17+");
            result.StoryArc.Should().Be("Volume Title, Aftermath");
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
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
            Mocker.GetMock<IComicArchiveMetadataReader>()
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
            Mocker.GetMock<IComicArchiveMetadataReader>()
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
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { BlackAndWhite = "Yes" } });

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_prefer_color_pixels_over_black_and_white_flag()
        {
            GivenArchivePages(Enumerable.Range(0, 5).Select(_ => CreateColorPngBytes()).ToArray());

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { BlackAndWhite = "Yes" } });

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.StandardRGB);
        }

        [Test]
        public void should_return_null_when_archive_throws_exception()
        {
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Throws(new InvalidOperationException("Corrupted archive"));

            var result = Subject.GetComicInfo(ArchivePath);

            result.Should().BeNull();
            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
