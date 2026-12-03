using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderFieldsFixture : ComicFileInfoReaderFixtureBase
    {
        [Test]
        public void should_populate_schema_revision_from_comic_info()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.SchemaRevision.Should().Be(ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION);
        }

        [Test]
        public void should_populate_container_format_from_archive()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Title.Should().Be("The First Chapter");
        }

        [Test]
        public void should_not_read_one_of_several_metron_info_stories_as_title()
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { MetronInfo = metronInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.Title.Should().BeNull();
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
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

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsRightToLeft.Should().BeFalse();
        }
    }
}
