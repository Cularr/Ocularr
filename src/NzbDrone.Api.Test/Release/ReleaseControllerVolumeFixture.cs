using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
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
    public class ReleaseControllerVolumeFixture : TestBase<ReleaseController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(1))
                  .Returns(new List<Work>
                  {
                      new() { Id = 10, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = false },
                      new() { Id = 20, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = true },
                      new() { Id = 30, SeriesId = 1, Kind = WorkKind.Volume, Number = 2, NumberLabel = "Special", InEdition = true },
                      new() { Id = 31, SeriesId = 1, Kind = WorkKind.Chapter, Number = 1, InEdition = true }
                  });

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.VolumeSearch(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                  .Setup(s => s.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                  .Returns<List<DownloadDecision>>(d => d);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.GetByVolume(It.IsAny<int>(), It.IsAny<int>(), null))
                  .Returns(new List<WorkHistory>());
        }

        private async Task<List<ReleaseResource>> GetReleases(int volumeWorkId)
        {
            return (await Subject.GetReleases(1, null, volumeWorkId)).Result.Should().BeOfType<Ok<List<ReleaseResource>>>().Subject.Value!;
        }

        [TestCase(20)]
        [TestCase(30)]
        public async Task should_search_volume_by_work_id(int volumeWorkId)
        {
            await GetReleases(volumeWorkId);

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.VolumeSearch(volumeWorkId, false, false, true, true), Times.Once());
            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.VolumeSearch(It.Is<int>(id => id != volumeWorkId), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IHistoryService>()
                  .Verify(v => v.GetByVolume(1, volumeWorkId, null), Times.Once());
        }

        [TestCase(31)]
        [TestCase(99)]
        public async Task should_not_search_work_that_is_not_a_volume_of_series(int volumeWorkId)
        {
            (await GetReleases(volumeWorkId)).Should().BeEmpty();

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.VolumeSearch(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }
    }
}
