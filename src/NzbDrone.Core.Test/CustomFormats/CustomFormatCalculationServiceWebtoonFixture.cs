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
    public class CustomFormatCalculationServiceWebtoonFixture : CoreTest<CustomFormatCalculationService>
    {
        private const string Webtoon = "Return of the Blossoming Blade c001 [WEBTOON]";

        private Series _series;
        private CustomFormat _webtoon;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Return of the Blossoming Blade").Build();
            _webtoon = new CustomFormat("Webtoon", new WebtoonSpecification());

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _webtoon });
        }

        private WorkFile WorkFile(string sceneName, bool? webtoon)
        {
            return new WorkFile
            {
                SceneName = sceneName,
                RelativePath = "Return of the Blossoming Blade - c001.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = webtoon.HasValue ? new ComicMediaInfoModel { IsWebtoon = webtoon.Value, ImageWidth = 800, ImageHeight = 12000 } : null
            };
        }

        [Test]
        public void should_match_webtoon_release()
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle(Webtoon),
                Series = _series,
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(remoteWork, 0).Should().Contain(_webtoon);
        }

        [Test]
        public void should_match_work_file_measured_as_webtoon()
        {
            Subject.ParseCustomFormat(WorkFile("Return of the Blossoming Blade c001", true), _series).Should().Contain(_webtoon);
        }

        [Test]
        public void should_prefer_measured_page_layout_over_title()
        {
            Subject.ParseCustomFormat(WorkFile(Webtoon, false), _series).Should().BeEmpty();
        }

        [Test]
        public void should_use_title_when_page_layout_was_not_measured()
        {
            var workFile = WorkFile(Webtoon, null);
            workFile.MediaInfo = new ComicMediaInfoModel { PageCount = 40 };

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_webtoon);
        }

        [Test]
        public void should_use_title_when_page_layout_was_not_measured_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Return of the Blossoming Blade c001 [WEBTOON].cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { PageCount = 40 }
            };

            Subject.ParseCustomFormat(localWork, "Return of the Blossoming Blade c001 [WEBTOON].cbz").Should().Contain(_webtoon);
        }

        [Test]
        public void should_use_title_without_media_info()
        {
            Subject.ParseCustomFormat(WorkFile(Webtoon, null), _series).Should().Contain(_webtoon);
        }

        [Test]
        public void should_use_webtoon_pack_folder_of_original_file_path()
        {
            var workFile = WorkFile(null, null);
            workFile.OriginalFilePath = "Return of the Blossoming Blade ch001-158 [WEBTOON]/c001.cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_webtoon);
        }

        [Test]
        public void should_use_webtoon_pack_name_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Return of the Blossoming Blade ch001-158 [WEBTOON]/c001.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                FolderChapterInfo = Parser.Parser.ParseTitle("Return of the Blossoming Blade ch001-158 [WEBTOON]")
            };

            Subject.ParseCustomFormat(localWork, "c001.cbz").Should().Contain(_webtoon);
        }

        [Test]
        public void should_use_unparsed_webtoon_folder_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Return of the Blossoming Blade [WEBTOON]/c001.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(localWork, "c001.cbz").Should().Contain(_webtoon);
        }

        [Test]
        public void should_use_webtoon_file_name_when_scene_name_is_unmarked()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/job/c001 [WEBTOON].cbz",
                SceneName = "Return of the Blossoming Blade c001 (Digital)",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(localWork, "c001 [WEBTOON].cbz").Should().Contain(_webtoon);
        }

        [Test]
        public void should_use_webtoon_download_title_for_unpacked_file()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Return of the Blossoming Blade [WEBTOON]/ocularr_unpack/0f1e/c001.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                DownloadItem = new DownloadClientItem { Title = "Return of the Blossoming Blade [WEBTOON]" }
            };

            Subject.ParseCustomFormat(localWork, "c001.cbz").Should().Contain(_webtoon);
        }

        [Test]
        public void should_match_local_work_measured_as_webtoon()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Return of the Blossoming Blade c001.cbz",
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { IsWebtoon = true, ImageWidth = 800, ImageHeight = 12000 }
            };

            Subject.ParseCustomFormat(localWork, "Return of the Blossoming Blade c001.cbz").Should().Contain(_webtoon);
        }

        [Test]
        public void should_match_webtoon_history_and_blocklist()
        {
            var history = new WorkHistory
            {
                SourceTitle = Webtoon,
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English },
                Data = new Dictionary<string, string>()
            };

            var blocklist = new Blocklist
            {
                SourceTitle = Webtoon,
                Quality = new QualityModel(Quality.WebRipHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(history, _series).Should().Contain(_webtoon);
            Subject.ParseCustomFormat(blocklist, _series).Should().Contain(_webtoon);
        }
    }
}
