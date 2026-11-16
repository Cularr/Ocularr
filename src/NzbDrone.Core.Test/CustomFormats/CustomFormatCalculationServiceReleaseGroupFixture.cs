using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats
{
    [TestFixture]
    public class CustomFormatCalculationServiceReleaseGroupFixture : CoreTest<CustomFormatCalculationService>
    {
        private Series _series;
        private CustomFormat _sameGroup;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Id = 4).With(s => s.Title = "Chainsaw Man").Build();
            _sameGroup = new CustomFormat("Same Release Group", new Core.CustomFormats.SeriesReleaseGroupSpecification());

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _sameGroup });

            Mocker.GetMock<ISeriesReleaseGroupService>()
                  .Setup(s => s.GetReleaseGroup(4))
                  .Returns("MangaRead");
        }

        private RemoteWork GivenRelease(string title)
        {
            return new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle(title),
                Series = _series,
                Languages = new List<Language> { Language.English }
            };
        }

        [Test]
        public void should_match_release_from_series_release_group()
        {
            Subject.ParseCustomFormat(GivenRelease("Chainsaw Man - c003 (WebRip) [MangaRead]"), 0).Should().Contain(_sameGroup);
        }

        [Test]
        public void should_not_match_release_from_other_group()
        {
            Subject.ParseCustomFormat(GivenRelease("Chainsaw Man 003 (2019) (Digital) (1r0n)"), 0).Should().NotContain(_sameGroup);
        }
    }
}
