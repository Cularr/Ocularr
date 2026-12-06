using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicReleaseGroupTagFixture : CoreTest<ComicFileInfoReader>
    {
        private const string ArchivePath = "/media/manga/chapter.cbz";

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(ArchivePath)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FolderExists(ArchivePath)).Returns(false);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.GetImageEntries(ArchivePath)).Returns([]);
        }

        private void GivenMetadata(ComicMetadata metadata)
        {
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(ArchivePath)).Returns(metadata);
        }

        [Test]
        public void should_add_release_group_marker()
        {
            new ComicMarkers { ReleaseGroup = "MangaRead" }.AddTo("TCB Scans").Should().Be("TCB Scans [ReleaseGroup: MangaRead]");
        }

        [Test]
        public void should_not_overwrite_existing_release_group_marker()
        {
            new ComicMarkers { ReleaseGroup = "MangaRead" }.AddTo("[ReleaseGroup: Other]").Should().Be("[ReleaseGroup: Other]");
        }

        [Test]
        public void should_replace_release_group_marker_literally()
        {
            new ComicMarkers { ReleaseGroup = "A$$B" }.ReplaceReleaseGroup("[ReleaseGroup: Old]").Should().Be("[ReleaseGroup: A$$B]");
        }

        [Test]
        public void should_remove_stale_release_group_marker_without_group()
        {
            new ComicMarkers().ReplaceReleaseGroup("TCB Scans [ReleaseGroup: Old]").Should().Be("TCB Scans");
        }

        [Test]
        public void should_take_release_group_of_file()
        {
            ComicMarkers.ForFile(new WorkFile { RelativePath = "c001.cbz", ReleaseGroup = "MangaRead" }).ReleaseGroup.Should().Be("MangaRead");
        }

        [TestCase(TranslationType.Fan, null, "MangaRead")]
        [TestCase(TranslationType.Fan, "Jane Doe", "Jane Doe")]
        [TestCase(TranslationType.Machine, null, null)]
        [TestCase(TranslationType.Unknown, null, null)]
        public void should_fill_empty_translator_of_fan_translation(TranslationType translationType, string translator, string expected)
        {
            new ComicMarkers { ReleaseGroup = "MangaRead", TranslationType = translationType }.AddTranslator(translator).Should().Be(expected);
        }

        [Test]
        public void should_read_release_group_from_scan_information()
        {
            GivenMetadata(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", ScanInformation = "TCB Scans [ReleaseGroup: MangaRead] (Fan TL)" } });

            Subject.GetComicInfo(ArchivePath).ReleaseGroup.Should().Be("MangaRead");
        }

        [Test]
        public void should_read_release_group_from_metron_info_notes()
        {
            GivenMetadata(new ComicMetadata { MetronInfo = new MetronInfoModel { Notes = "[ReleaseGroup: MangaRead]" } });

            Subject.GetComicInfo(ArchivePath).ReleaseGroup.Should().Be("MangaRead");
        }

        [Test]
        public void should_read_comic_info_translator_when_metron_info_has_none()
        {
            GivenMetadata(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", Translator = "MangaRead" }, MetronInfo = new MetronInfoModel() });

            Subject.GetComicInfo(ArchivePath).Translators.Should().Be("MangaRead");
        }

        [Test]
        public void should_not_take_release_group_marker_as_scan_source()
        {
            GivenMetadata(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title", ScanInformation = "[ReleaseGroup: MangaRead] (Upscaled)" } });

            Subject.GetComicInfo(ArchivePath).QualitySource.Should().Be(QualitySource.Unknown);
        }

        [Test]
        public void should_use_tagged_release_group_when_names_have_none()
        {
            var localWork = new LocalWork
            {
                FileChapterInfo = Parser.Parser.ParseTitle("Series Title - c001"),
                Path = "/media/manga/Series Title - c001.cbz",
                MediaInfo = new ComicMediaInfoModel { ReleaseGroup = "MangaRead" }
            };

            new AggregateReleaseGroup().Aggregate(localWork, null).ReleaseGroup.Should().Be("MangaRead");
        }

        [Test]
        public void should_prefer_release_group_from_names()
        {
            var localWork = new LocalWork
            {
                FileChapterInfo = Parser.Parser.ParseTitle("Series Title - c001 [Group]"),
                Path = "/media/manga/Series Title - c001 [Group].cbz",
                MediaInfo = new ComicMediaInfoModel { ReleaseGroup = "MangaRead" }
            };

            new AggregateReleaseGroup().Aggregate(localWork, null).ReleaseGroup.Should().Be("Group");
        }
    }
}
