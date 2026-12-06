using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats
{
    [TestFixture]
    public class CustomFormatCalculationServiceUpscaleFixture : CoreTest<CustomFormatCalculationService>
    {
        private const string Upscaled = "Series Title v07 (Digital) [waifu2x]";

        private Series _series;
        private CustomFormat _upscaled;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Series Title").Build();
            _upscaled = new CustomFormat("Upscaled", new UpscaleSpecification());

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _upscaled });
        }

        private WorkFile WorkFile(string sceneName, bool? upscaled)
        {
            return new WorkFile
            {
                SceneName = sceneName,
                RelativePath = "Series Title - Vol07.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = upscaled.HasValue ? new ComicMediaInfoModel { IsUpscaled = upscaled.Value } : null
            };
        }

        [Test]
        public void should_match_upscaled_release()
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle(Upscaled),
                Series = _series,
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(remoteWork, 0).Should().Contain(_upscaled);
        }

        [Test]
        public void should_match_work_file_with_detected_upscale()
        {
            Subject.ParseCustomFormat(WorkFile("Series Title v07 (Digital)", true), _series).Should().Contain(_upscaled);
        }

        [Test]
        public void should_use_title_when_work_file_is_not_detected_as_upscaled()
        {
            Subject.ParseCustomFormat(WorkFile(Upscaled, false), _series).Should().Contain(_upscaled);
        }

        [Test]
        public void should_use_file_name_without_scene_name()
        {
            var workFile = WorkFile(null, null);
            workFile.RelativePath = "Series Title v07 (Upscaled).cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_upscaled);
        }

        [Test]
        public void should_use_upscaled_pack_folder_of_original_file_path()
        {
            var workFile = WorkFile(null, false);
            workFile.OriginalFilePath = "Series Title v01-v03 (Upscaled)/Series Title v01.cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_upscaled);
        }

        [Test]
        public void should_use_upscaled_pack_name_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Series Title v01-v03 (Upscaled)/Series Title v01.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                FolderChapterInfo = Parser.Parser.ParseTitle("Series Title v01-v03 (Upscaled)")
            };

            Subject.ParseCustomFormat(localWork, "Series Title v01.cbz").Should().Contain(_upscaled);
        }

        [Test]
        public void should_use_unparsed_upscaled_folder_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Series Title (Upscaled)/Series Title v01 Digital.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(localWork, "Series Title v01 Digital.cbz").Should().Contain(_upscaled);
        }

        [Test]
        public void should_use_upscaled_file_name_when_scene_name_is_unmarked()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/job/chapter (Upscaled).cbz",
                SceneName = "Series Title c059 (Digital)",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(localWork, "chapter (Upscaled).cbz").Should().Contain(_upscaled);
        }

        [Test]
        public void should_use_upscaled_download_title_for_unpacked_file()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Series Title (Upscaled)/ocularr_unpack/0f1e/Series Title v01 Digital.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                DownloadItem = new DownloadClientItem { Title = "Series Title (Upscaled)" }
            };

            Subject.ParseCustomFormat(localWork, "Series Title v01 Digital.cbz").Should().Contain(_upscaled);
        }

        [Test]
        public void should_not_match_plain_work_file()
        {
            Subject.ParseCustomFormat(WorkFile("Series Title v07 (Digital)", false), _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_local_work_with_detected_upscale()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Series Title v07.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { IsUpscaled = true }
            };

            Subject.ParseCustomFormat(localWork, "Series Title v07.cbz").Should().Contain(_upscaled);
        }

        [Test]
        public void should_match_upscaled_history_and_blocklist()
        {
            var history = new WorkHistory
            {
                SourceTitle = Upscaled,
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                Data = new Dictionary<string, string>()
            };

            var blocklist = new Blocklist
            {
                SourceTitle = Upscaled,
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(history, _series).Should().Contain(_upscaled);
            Subject.ParseCustomFormat(blocklist, _series).Should().Contain(_upscaled);
        }
    }
}
