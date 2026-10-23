using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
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
    public class CustomFormatCalculationServiceColorFixture : CoreTest<CustomFormatCalculationService>
    {
        private Series _series;
        private CustomFormat _color;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Chainsaw Man").Build();
            _color = new CustomFormat("Color", new ColorSpecification { Value = (int)ComicColor.Color });

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _color });
        }

        private WorkFile WorkFile(string sceneName, ComicColorProfile? profile)
        {
            return new WorkFile
            {
                SceneName = sceneName,
                RelativePath = "Chainsaw Man - Vol01.cbz",
                Quality = new QualityModel(Quality.DigitalHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = profile.HasValue ? new ComicMediaInfoModel { ColorProfile = profile.Value } : null
            };
        }

        [Test]
        public void should_match_colored_release()
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle("Chainsaw Man - Digital Colored Comics v01 (2022) (Colored Council)"),
                Series = _series,
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(remoteWork, 0).Should().Contain(_color);
        }

        [Test]
        public void should_match_work_file_with_detected_color()
        {
            Subject.ParseCustomFormat(WorkFile("Chainsaw Man v01 (Digital)", ComicColorProfile.StandardRGB), _series).Should().Contain(_color);
        }

        [Test]
        public void should_use_title_when_work_file_color_is_unknown()
        {
            Subject.ParseCustomFormat(WorkFile("Chainsaw Man - Digital Colored Comics v01", null), _series).Should().Contain(_color);
        }

        [Test]
        public void should_use_file_name_when_scene_name_and_color_are_unknown()
        {
            var workFile = WorkFile(null, null);
            workFile.RelativePath = "Chainsaw Man v01 Full Color.cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_color);
        }

        [Test]
        public void should_prefer_detected_grayscale_over_title()
        {
            Subject.ParseCustomFormat(WorkFile("Chainsaw Man - Digital Colored Comics v01", ComicColorProfile.Grayscale), _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_local_work_with_detected_color()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Chainsaw Man v01.cbz",
                Quality = new QualityModel(Quality.DigitalHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { ColorProfile = ComicColorProfile.StandardRGB }
            };

            Subject.ParseCustomFormat(localWork, "Chainsaw Man v01.cbz").Should().Contain(_color);
        }

        [Test]
        public void should_match_colored_history_and_blocklist()
        {
            var history = new ChapterHistory
            {
                SourceTitle = "Chainsaw Man - Digital Colored Comics v01 (2022) (Colored Council)",
                Quality = new QualityModel(Quality.DigitalHQ),
                Languages = new List<Language> { Language.English },
                Data = new Dictionary<string, string>()
            };

            var blocklist = new Blocklist
            {
                SourceTitle = "Chainsaw Man - Digital Colored Comics v01 (2022) (Colored Council)",
                Quality = new QualityModel(Quality.DigitalHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(history, _series).Should().Contain(_color);
            Subject.ParseCustomFormat(blocklist, _series).Should().Contain(_color);
        }
    }
}
