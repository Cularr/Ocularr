using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagMarkerFixture : ComicTagFixtureBase<ComicTagService>
    {
        [SetUp]
        public void SetupFile()
        {
            _file = new WorkFile
            {
                Series = new Series { Title = "Series Title", OriginalLanguage = Language.Japanese },
                Works = new List<Work> { new Work { Number = 59 } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" },
                SceneName = "Series Title c059 (Fan TL) [waifu2x]",
                Path = @"C:\library\Series Title\Chapter 59.cbz".AsOsAgnostic()
            };
        }

        [Test]
        public void should_write_markers_into_scan_information()
        {
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation == "(Fan TL) (Upscaled)"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_existing_scan_information()
        {
            var existing = BuildComicInfo(_file);
            existing.ScanInformation = "TCB Scans";
            _file.MediaInfo.ScanInformation = "TCB Scans";
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation == "TCB Scans (Fan TL) (Upscaled)"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_write_markers_into_metron_info_notes()
        {
            GivenWritableFile(ComicTagTestFormat.MetronInfo, null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Notes == "(Fan TL) (Upscaled)")), Times.Once());
        }

        [Test]
        public void should_not_write_markers_when_tag_writing_is_disabled()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null, mode: null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
        }

        [Test]
        public void should_write_release_group_and_fan_translator()
        {
            _file.ReleaseGroup = "MangaRead";
            var existing = BuildComicInfo(_file);
            existing.Translator = null;
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation == "(Fan TL) (Upscaled) [ReleaseGroup: MangaRead]" && c.Translator == "MangaRead"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_translator_of_file_over_series_translator()
        {
            _file.Series.Value.Creators = new List<Creator> { new Creator { Name = "Official TL", Roles = new List<CreatorRole> { CreatorRole.Translator } } };
            var existing = BuildComicInfo(_file);
            existing.Translator = "Jane Doe";
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);

            Subject.WriteTags(_file, false, true);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Translator == "Jane Doe"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_prefer_fan_release_group_over_series_translator()
        {
            _file.ReleaseGroup = "MangaRead";
            _file.Series.Value.Creators = new List<Creator> { new Creator { Name = "Official TL", Roles = new List<CreatorRole> { CreatorRole.Translator } } };
            var existing = BuildComicInfo(_file);
            existing.Translator = null;
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Translator == "MangaRead"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_translator_and_release_group_from_metron_info()
        {
            _file.ReleaseGroup = "Repack";
            var existing = BuildComicInfo(_file);
            existing.Translator = null;
            var metronInfo = new MetronInfoModel { Notes = "[ReleaseGroup: Original]" };
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);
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
            var existing = BuildComicInfo(_file);
            existing.ScanInformation = "[ReleaseGroup: Original]";
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);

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
            var existing = BuildComicInfo(_file);
            existing.Translator = null;
            var metronInfo = new MetronInfoModel { Notes = "[ReleaseGroup: Original]" };
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);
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
            var existing = BuildComicInfo(_file);
            existing.ScanInformation = null;
            var metronInfo = new MetronInfoModel { Notes = "[ReleaseGroup: Original]" };
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);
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
            var existing = BuildComicInfo(_file);
            existing.Translator = null;
            existing.ScanInformation = "(Fan TL) [ReleaseGroup: MangaRead]";
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Translator == "MangaRead"), It.IsAny<MetronInfoModel>()), Times.Once());
        }
    }
}
