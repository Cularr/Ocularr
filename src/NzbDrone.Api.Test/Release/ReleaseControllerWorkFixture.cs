using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.History;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Release;

namespace NzbDrone.Api.Test.Release
{
    [TestFixture]
    public class ReleaseControllerWorkFixture : TestBase<ReleaseController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new() { Id = 10, SeriesId = 2 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(2))
                  .Returns(new List<Work> { new() { Id = 9, SeriesId = 2 }, new() { Id = 10, SeriesId = 2 } });

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.WorkSearch(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                  .Setup(s => s.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                  .Returns<List<DownloadDecision>>(d => d);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByWorkId(It.IsAny<int>()))
                  .Returns(new List<WorkHistory>());
        }

        [Test]
        public async Task should_search_a_work_in_the_given_series()
        {
            await Subject.GetReleases(2, 10, null);

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.WorkSearch(It.Is<Work>(w => w.Id == 10 && w.SeriesId == 2), true, true), Times.Once());
        }

        [Test]
        public async Task should_search_a_work_without_series_as_before()
        {
            await Subject.GetReleases(null, 10, null);

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.WorkSearch(10, true, true), Times.Once());
        }

        [Test]
        public void should_return_not_found_when_the_series_does_not_link_the_work()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(3, It.IsAny<IEnumerable<int>>()))
                  .Throws(new ApplicationException("Expected query to return 1 rows but returned 0"));

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(3))
                  .Returns(new List<Work> { new() { Id = 11, SeriesId = 3 } });

            var ex = Assert.ThrowsAsync<NzbDrone.Core.Exceptions.NzbDroneClientException>(async () => await Subject.GetReleases(3, 10, null));

            ex.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}
