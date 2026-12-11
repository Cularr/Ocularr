using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.CustomFormats
{
    [TestFixture]
    public class CustomFormatCalculationServiceEditionLanguageFixture : CoreTest<CustomFormatCalculationService>
    {
        private Series _series;
        private CustomFormat _editionLanguage;
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Id = 4).With(s => s.Title = "Series Title").Build();
            _editionLanguage = new CustomFormat("Edition Language", new Core.CustomFormats.EditionLanguageSpecification());
            _works = new List<Work> { new() { Id = 12, Kind = WorkKind.Volume, Number = 1 } };

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _editionLanguage });

            Mocker.GetMock<IWorkEditionService>()
                  .Setup(s => s.GetEdition(_series, It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 12 }))))
                  .Returns(new WorkCollection { Language = "de" });
        }

        [Test]
        public void should_match_release_in_language_of_its_edition()
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle("Series Title v01 (Digital) (Group)"),
                Series = _series,
                Works = _works,
                Languages = new List<Language> { Language.German }
            };

            Subject.ParseCustomFormat(remoteWork, 0).Should().Contain(_editionLanguage);
        }

        [Test]
        public void should_match_imported_file_in_language_of_its_edition()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = "/data/Series Title/Series Title v01.cbz",
                Works = _works,
                Quality = new QualityModel(Quality.DigitalHQ),
                Languages = new List<Language> { Language.German }
            };

            Subject.ParseCustomFormat(localWork, "Series Title v01.cbz").Should().Contain(_editionLanguage);
        }

        [Test]
        public void should_match_work_file_in_language_of_its_edition()
        {
            var workFile = new WorkFile
            {
                RelativePath = "Series Title v01.cbz",
                Quality = new QualityModel(Quality.DigitalHQ),
                Languages = new List<Language> { Language.German },
                Works = new LazyLoaded<List<Work>>(_works)
            };

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_editionLanguage);
        }

        [Test]
        public void should_match_blocklisted_release_in_language_of_its_edition()
        {
            var blocklist = new Blocklist
            {
                SourceTitle = "Series Title v01 (Digital) (Group)",
                Quality = new QualityModel(Quality.DigitalHQ),
                WorkIds = new List<int> { 12 },
                Languages = new List<Language> { Language.German }
            };

            Subject.ParseCustomFormat(blocklist, _series).Should().Contain(_editionLanguage);
        }

        [Test]
        public void should_match_history_in_language_of_its_edition()
        {
            var history = new WorkHistory
            {
                SourceTitle = "Series Title v01 (Digital) (Group)",
                Quality = new QualityModel(Quality.DigitalHQ),
                WorkId = 12,
                Languages = new List<Language> { Language.German },
                Data = new Dictionary<string, string>()
            };

            Subject.ParseCustomFormat(history, _series).Should().Contain(_editionLanguage);
        }
    }
}
