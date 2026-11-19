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
    public class CustomFormatCalculationServiceCoverToCoverFixture : CoreTest<CustomFormatCalculationService>
    {
        private const string CoverToCover = "Master Keaton v01 (c2c) (Trite)";

        private Series _series;
        private CustomFormat _c2c;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Master Keaton").Build();
            _c2c = new CustomFormat("c2c", new CoverToCoverSpecification());

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _c2c });
        }

        private WorkFile WorkFile(string sceneName, bool? c2c)
        {
            return new WorkFile
            {
                SceneName = sceneName,
                RelativePath = "Master Keaton - Vol01.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = c2c.HasValue ? new ComicMediaInfoModel { IsCoverToCover = c2c.Value } : null
            };
        }

        [Test]
        public void should_match_c2c_release()
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle(CoverToCover),
                Series = _series,
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(remoteWork, 0).Should().Contain(_c2c);
        }

        [Test]
        public void should_match_work_file_with_detected_cover_to_cover()
        {
            Subject.ParseCustomFormat(WorkFile("Master Keaton v01 (Digital)", true), _series).Should().Contain(_c2c);
        }

        [Test]
        public void should_use_title_when_work_file_is_not_detected_as_c2c()
        {
            Subject.ParseCustomFormat(WorkFile(CoverToCover, false), _series).Should().Contain(_c2c);
        }

        [Test]
        public void should_use_file_name_without_scene_name()
        {
            var workFile = WorkFile(null, null);
            workFile.RelativePath = "Master Keaton v01 (c2c).cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_c2c);
        }

        [Test]
        public void should_use_c2c_pack_folder_of_original_file_path()
        {
            var workFile = WorkFile(null, false);
            workFile.OriginalFilePath = "Master Keaton v01-10 (c2c) (Trite)/Master Keaton v01.cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_c2c);
        }

        [Test]
        public void should_use_c2c_pack_name_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Master Keaton v01-10 (c2c) (Trite)/Master Keaton v01.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                FolderChapterInfo = Parser.Parser.ParseTitle("Master Keaton v01-10 (c2c) (Trite)")
            };

            Subject.ParseCustomFormat(localWork, "Master Keaton v01.cbz").Should().Contain(_c2c);
        }

        [Test]
        public void should_use_unparsed_cover_to_cover_folder_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Master Keaton (c2c)/Master Keaton v01.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(localWork, "Master Keaton v01.cbz").Should().Contain(_c2c);
        }

        [Test]
        public void should_use_c2c_file_name_when_scene_name_is_unmarked()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/job/volume (c2c).cbz",
                SceneName = "Master Keaton v01 (Digital)",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(localWork, "volume (c2c).cbz").Should().Contain(_c2c);
        }

        [Test]
        public void should_use_c2c_download_title_for_unpacked_file()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Master Keaton (c2c)/ocularr_unpack/0f1e/Master Keaton v01.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                DownloadItem = new DownloadClientItem { Title = "Master Keaton (c2c)" }
            };

            Subject.ParseCustomFormat(localWork, "Master Keaton v01.cbz").Should().Contain(_c2c);
        }

        [Test]
        public void should_not_match_plain_work_file()
        {
            Subject.ParseCustomFormat(WorkFile("Master Keaton v01 (Digital)", false), _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_local_work_with_detected_cover_to_cover()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Master Keaton v01.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { IsCoverToCover = true }
            };

            Subject.ParseCustomFormat(localWork, "Master Keaton v01.cbz").Should().Contain(_c2c);
        }

        [Test]
        public void should_match_c2c_history_and_blocklist()
        {
            var history = new WorkHistory
            {
                SourceTitle = CoverToCover,
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                Data = new Dictionary<string, string>()
            };

            var blocklist = new Blocklist
            {
                SourceTitle = CoverToCover,
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(history, _series).Should().Contain(_c2c);
            Subject.ParseCustomFormat(blocklist, _series).Should().Contain(_c2c);
        }
    }
}
