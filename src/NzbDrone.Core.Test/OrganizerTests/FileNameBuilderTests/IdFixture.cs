using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class IdFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                      .CreateNew()
                      .With(s => s.Title = "Series Title")
                      .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000012345"))
                      .Build();

            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                  .Returns(new List<ExternalLink>());
        }

        [Test]
        public void should_add_series_baka_id()
        {
            _namingConfig.SeriesFolderFormat = "{Series Title} ({Series GutterId})";

            Subject.GetSeriesFolder(_series)
                   .Should().Be($"Series Title ({_series.ForeignSeriesId})");
        }

        [Test]
        public void should_add_kitsu_id()
        {
            _namingConfig.SeriesFolderFormat = "{Series Title} ({KitsuId})";

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                  .Returns(new List<ExternalLink> { new ExternalLink { Name = "Kitsu", ExternalId = "68" } });

            Subject.GetSeriesFolder(_series)
                   .Should().Be("Series Title (68)");
        }

        [Test]
        public void should_add_mal_id()
        {
            _namingConfig.SeriesFolderFormat = "{Series Title} ({MyAnimeListId})";

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                  .Returns(new List<ExternalLink> { new ExternalLink { Name = "MyAnimeList", ExternalId = "26" } });

            Subject.GetSeriesFolder(_series)
                   .Should().Be("Series Title (26)");
        }
    }
}
