using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class ExternalLinkResolverFixture : CoreTest<ExternalLinkResolver>
    {
        private readonly Series _series = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title" };

        [Test]
        public void should_resolve_id_through_source_route()
        {
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByExternalId("comicvine", "49901", Language.English))
                  .Returns(new List<Series> { _series });

            Subject.Resolve(new ExternalLink { Name = "Comic Vine", ExternalId = "49901" }, Language.English).Should().BeSameAs(_series);
        }

        [Test]
        public void should_resolve_url_without_id_through_link_route()
        {
            var url = "https://comicvine.gamespot.com/series-title/4050-49901/";

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByExternalLink(new Uri(url), Language.English))
                  .Returns(new List<Series> { _series });

            Subject.Resolve(new ExternalLink { Url = url }, Language.English).Should().BeSameAs(_series);
        }

        [Test]
        public void should_resolve_comicvine_issue_url_through_work_route()
        {
            var url = "https://comicvine.gamespot.com/the-series-title-1/4000-38957/";

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkLink(new Uri(url), Language.English))
                  .Returns(new List<Series> { _series });

            Subject.Resolve(new ExternalLink { Url = url }, Language.English).Should().BeSameAs(_series);

            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeriesByExternalLink(It.IsAny<Uri>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_prefer_library_series_with_same_work_link()
        {
            var link = new ExternalLink { Url = "https://comicvine.gamespot.com/series-title-1/4000-140529/" };

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(link))
                  .Returns(new List<Series> { _series });

            Subject.Resolve(link, Language.English).Should().BeSameAs(_series);

            Mocker.GetMock<ISearchForNewSeries>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_prefer_library_series_with_same_id()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(link))
                  .Returns(_series);

            Subject.Resolve(link, Language.English).Should().BeSameAs(_series);

            Mocker.GetMock<ISearchForNewSeries>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_prefer_library_series_with_same_url()
        {
            var url = "https://comicvine.gamespot.com/series-title/4050-49901/";

            var link = new ExternalLink { Url = url };

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(link))
                  .Returns(_series);

            Subject.Resolve(link, Language.English).Should().BeSameAs(_series);

            Mocker.GetMock<ISearchForNewSeries>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_return_null_when_nothing_matches()
        {
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()))
                  .Returns(new List<Series>());

            Subject.Resolve(new ExternalLink { Name = "Metron", ExternalId = "1" }, Language.English).Should().BeNull();
        }

        [Test]
        public void should_return_null_for_link_without_id_or_url()
        {
            Subject.Resolve(new ExternalLink { Name = "Metron" }, Language.English).Should().BeNull();

            Mocker.GetMock<ISearchForNewSeries>().VerifyNoOtherCalls();
        }
    }
}
