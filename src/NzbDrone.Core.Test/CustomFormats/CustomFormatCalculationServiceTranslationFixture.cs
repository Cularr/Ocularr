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
    public class CustomFormatCalculationServiceTranslationFixture : CoreTest<CustomFormatCalculationService>
    {
        private Series _series;
        private CustomFormat _fan;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Series Title").Build();
            _fan = new CustomFormat("Fan Translation", new TranslationSpecification { Value = (int)ComicTranslation.Fan });

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _fan });
        }

        private WorkFile WorkFile(string sceneName, TranslationType? translation)
        {
            return new WorkFile
            {
                SceneName = sceneName,
                RelativePath = "Series Title - Vol07.cbz",
                Quality = new QualityModel(Quality.ScanHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = translation.HasValue ? new ComicMediaInfoModel { TranslationType = translation.Value } : null
            };
        }

        [Test]
        public void should_match_fan_translated_release()
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle("Series Title v07 Ch.059.1 (HD SCANlation)"),
                Series = _series,
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(remoteWork, 0).Should().Contain(_fan);
        }

        [Test]
        public void should_match_work_file_with_detected_fan_translation()
        {
            Subject.ParseCustomFormat(WorkFile("Series Title v07 (Digital)", TranslationType.Fan), _series).Should().Contain(_fan);
        }

        [Test]
        public void should_use_title_when_work_file_translation_is_unknown()
        {
            Subject.ParseCustomFormat(WorkFile("Series Title v07 Ch.059.1 (HD SCANlation)", null), _series).Should().Contain(_fan);
        }

        [Test]
        public void should_use_file_name_when_scene_name_and_translation_are_unknown()
        {
            var workFile = WorkFile(null, null);
            workFile.RelativePath = "Series Title v07 (Fan TL).cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_fan);
        }

        [Test]
        public void should_prefer_detected_machine_translation_over_title()
        {
            Subject.ParseCustomFormat(WorkFile("Series Title v07 Ch.059.1 (HD SCANlation)", TranslationType.Machine), _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_local_work_with_detected_fan_translation()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/downloads/Series Title v07.cbz",
                Quality = new QualityModel(Quality.ScanHQ),
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { TranslationType = TranslationType.Fan }
            };

            Subject.ParseCustomFormat(localWork, "Series Title v07.cbz").Should().Contain(_fan);
        }

        [Test]
        public void should_match_fan_translated_history_and_blocklist()
        {
            var history = new WorkHistory
            {
                SourceTitle = "Series Title v07 Ch.059.1 (HD SCANlation)",
                Quality = new QualityModel(Quality.ScanHQ),
                Languages = new List<Language> { Language.English },
                Data = new Dictionary<string, string>()
            };

            var blocklist = new Blocklist
            {
                SourceTitle = "Series Title v07 Ch.059.1 (HD SCANlation)",
                Quality = new QualityModel(Quality.ScanHQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(history, _series).Should().Contain(_fan);
            Subject.ParseCustomFormat(blocklist, _series).Should().Contain(_fan);
        }
    }
}
