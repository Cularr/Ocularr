using System.Collections.Generic;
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

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(setting);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(format);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.CanWrite(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing ?? Subject.GetChapterMetadata(_file));

            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns(() => new MetronInfoModel { Number = "59" });
        }

        [Test]
        public void should_write_markers_into_scan_information()
        {
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.ComicInfo);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>()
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

            Mocker.GetMock<IComicArchiveService>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.ScanInformation == "TCB Scans (Fan TL) (Upscaled)"), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_write_markers_into_metron_info_notes()
        {
            GivenWritableFile(WriteComicTagsType.AllFiles, WriteComicTagsFormat.MetronInfo);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>()
                  .Verify(v => v.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Notes == "(Fan TL) (Upscaled)")), Times.Once());
        }

        [Test]
        public void should_not_write_markers_when_tag_writing_is_disabled()
        {
            GivenWritableFile(WriteComicTagsType.No, WriteComicTagsFormat.Both);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>()
                  .Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
        }
    }
}
