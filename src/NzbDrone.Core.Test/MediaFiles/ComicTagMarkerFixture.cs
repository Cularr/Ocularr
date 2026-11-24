using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagMarkerFixture : CoreTest<ComicTagService>
    {
        private WorkFile _file;

        [SetUp]
        public void Setup()
        {
            GivenComicTagServices();

            _file = new WorkFile
            {
                Series = new Series { Title = "Choujin X", OriginalLanguage = Language.Japanese },
                Works = new List<Work> { new Work { Number = 59 } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" },
                SceneName = "Choujin X c059 (Fan TL) [waifu2x]",
                Path = @"C:\library\Choujin X\Chapter 59.cbz".AsOsAgnostic()
            };
        }

        private void GivenWritableFile(WriteComicTagsType setting, WriteComicTagsFormat format, ComicInfoModel existing = null)
        {
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());
            GivenComicTagServices();

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(setting);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(format);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing ?? Subject.GetChapterMetadata(_file));

            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns(() => new MetronInfoModel { Number = "59" });
        }

        [Test]
        public void should_write_markers_into_scan_information()
        {
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation == "(Fan TL) (Upscaled)"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_existing_scan_information()
        {
            var existing = Subject.GetChapterMetadata(_file);
            existing.ScanInformation = "TCB Scans";
            _file.MediaInfo.ScanInformation = "TCB Scans";
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation == "TCB Scans (Fan TL) (Upscaled)"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_write_markers_into_metron_info_notes()
        {
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.MetronInfo);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Notes == "(Fan TL) (Upscaled)")), Times.Once());
        }

        [Test]
        public void should_not_write_markers_when_tag_writing_is_disabled()
        {
            GivenWritableFile(WriteComicTagsType.No, WriteComicTagsFormat.Both);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
        }

        [Test]
        public void should_write_release_group_and_fan_translator()
        {
            _file.ReleaseGroup = "MangaRead";
            var existing = Subject.GetChapterMetadata(_file);
            existing.Translator = null;
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation == "(Fan TL) (Upscaled) [ReleaseGroup: MangaRead]" && c.Translator == "MangaRead"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_translator_of_file_over_series_translator()
        {
            _file.Series.Value.Creators = new List<Creator> { new Creator { Name = "Official TL", Roles = new List<CreatorRole> { CreatorRole.Translator } } };
            var existing = Subject.GetChapterMetadata(_file);
            existing.Translator = "Jane Doe";
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);

            Subject.WriteTags(_file, false, true);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Translator == "Jane Doe"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_prefer_fan_release_group_over_series_translator()
        {
            _file.ReleaseGroup = "MangaRead";
            _file.Series.Value.Creators = new List<Creator> { new Creator { Name = "Official TL", Roles = new List<CreatorRole> { CreatorRole.Translator } } };
            var existing = Subject.GetChapterMetadata(_file);
            existing.Translator = null;
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Translator == "MangaRead"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_translator_and_release_group_from_metron_info()
        {
            _file.ReleaseGroup = "Repack";
            var existing = Subject.GetChapterMetadata(_file);
            existing.Translator = null;
            var metronInfo = new MetronInfoModel { Notes = "[ReleaseGroup: Original]" };
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetronInfo(_file.Path)).Returns(metronInfo);
            Mocker.GetMock<IMetronInfoMapper>().Setup(s => s.ConvertToComicInfo(metronInfo)).Returns(new ComicInfoModel { Translator = "Jane Doe" });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Translator == "Jane Doe" && c.ScanInformation.Contains("[ReleaseGroup: Original]") && !c.ScanInformation.Contains("Repack")), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_release_group_marker_of_archive_over_cached_scan_information()
        {
            _file.ReleaseGroup = "Repack";
            _file.MediaInfo.ScanInformation = "[ReleaseGroup: Old]";
            var existing = Subject.GetChapterMetadata(_file);
            existing.ScanInformation = "[ReleaseGroup: Original]";
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation.Contains("[ReleaseGroup: Original]") && !c.ScanInformation.Contains("Old")), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_preview_translator_and_release_group_from_metron_info()
        {
            _file.Id = 5;
            _file.SeriesId = 1;
            _file.ReleaseGroup = "Repack";
            var existing = Subject.GetChapterMetadata(_file);
            existing.Translator = null;
            var metronInfo = new MetronInfoModel { Notes = "[ReleaseGroup: Original]" };
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetronInfo(_file.Path)).Returns(metronInfo);
            Mocker.GetMock<IMetronInfoMapper>().Setup(s => s.ConvertToComicInfo(metronInfo)).Returns(new ComicInfoModel { Translator = "Jane Doe" });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.Get(5)).Returns(_file);

            var changes = Subject.GetRetagPreview(1, 5).Single().Changes;

            changes["Translator"].Item2.Should().Be("Jane Doe");
            changes["ScanInformation"].Item2.Should().Contain("[ReleaseGroup: Original]");
        }

        [Test]
        public void should_replace_cached_release_group_marker_with_metron_marker()
        {
            _file.MediaInfo.ScanInformation = "[ReleaseGroup: Old]";
            var existing = Subject.GetChapterMetadata(_file);
            existing.ScanInformation = null;
            var metronInfo = new MetronInfoModel { Notes = "[ReleaseGroup: Original]" };
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetronInfo(_file.Path)).Returns(metronInfo);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation.Contains("[ReleaseGroup: Original]") && !c.ScanInformation.Contains("Old")), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_use_fan_translation_marker_of_archive_for_translator()
        {
            _file.SceneName = null;
            _file.Series.Value.Creators = new List<Creator> { new Creator { Name = "Official TL", Roles = new List<CreatorRole> { CreatorRole.Translator } } };
            var existing = Subject.GetChapterMetadata(_file);
            existing.Translator = null;
            existing.ScanInformation = "(Fan TL) [ReleaseGroup: MangaRead]";
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Translator == "MangaRead"), It.IsAny<MetronInfoModel>()), Times.Once());
        }
    }
}
