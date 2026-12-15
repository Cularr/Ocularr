using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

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
            _series = Builder<Series>.CreateNew().With(s => s.Id = 4).With(s => s.Title = "Series Title").Build();
            _sameGroup = new CustomFormat("Same Release Group", new Core.CustomFormats.EditionReleaseGroupSpecification());

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _sameGroup });

            Mocker.GetMock<IEditionReleaseGroupService>()
                  .Setup(s => s.GetReleaseGroup(_series, It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 11 })), EditionReleaseGroupMode.MostUsed))
                  .Returns("MangaRead");
        }

        private RemoteWork GivenRelease(string title)
        {
            return new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle(title),
                Series = _series,
                Works = new List<Work> { new() { Id = 11, Kind = WorkKind.Chapter, Number = 3 } },
                Languages = new List<Language> { Language.English }
            };
        }

        [Test]
        public void should_match_release_from_edition_release_group()
        {
            Subject.ParseCustomFormat(GivenRelease("Series Title - c003 (WebRip) [MangaRead]"), 0).Should().Contain(_sameGroup);
        }

        [Test]
        public void should_not_match_release_from_other_group()
        {
            Subject.ParseCustomFormat(GivenRelease("Series Title 003 (2019) (Digital) (1r0n)"), 0).Should().NotContain(_sameGroup);
        }

        [Test]
        public void should_not_look_up_release_group_without_edition_release_group_specification()
        {
            Mocker.GetMock<ICustomFormatService>().Setup(s => s.All()).Returns(new List<CustomFormat>());

            Subject.ParseCustomFormat(GivenRelease("Series Title - c003 (WebRip) [MangaRead]"), 0);

            Mocker.GetMock<IEditionReleaseGroupService>()
                  .Verify(s => s.GetReleaseGroup(It.IsAny<Series>(), It.IsAny<IEnumerable<int>>(), It.IsAny<EditionReleaseGroupMode>()), Times.Never());
        }
    }
}
