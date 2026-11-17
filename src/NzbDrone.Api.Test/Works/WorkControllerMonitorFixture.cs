using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Works;

namespace NzbDrone.Api.Test.Works
{
    [TestFixture]
    public class WorkControllerMonitorFixture : TestBase<WorkController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work>());
        }

        [Test]
        public void should_set_exact_works_when_bound_works_excluded()
        {
            Subject.SetWorksMonitored(new WorksMonitoredResource { WorkIds = new List<int> { 10 }, Monitored = false, IncludeBoundWorks = false });

            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(new List<int> { 10 }, false, false), Times.Once());
            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(10, It.IsAny<bool>(), It.IsAny<int?>()), Times.Never());
        }

        [Test]
        public void should_include_bound_works_by_default()
        {
            Subject.SetWorksMonitored(new WorksMonitoredResource { WorkIds = new List<int> { 10, 20 }, Monitored = true });

            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(new List<int> { 10, 20 }, true, true), Times.Once());
        }

        private void GivenSharedWork()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWork(10))
                  .Returns(new Work { Id = 10, SeriesId = 1, Monitored = true });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new() { Id = 10, SeriesId = 1, Monitored = true } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(2))
                  .Returns(new List<Work> { new() { Id = 10, SeriesId = 2, Monitored = false }, new() { Id = 30, SeriesId = 2, Monitored = true } });
        }

        [Test]
        public void should_return_works_of_the_series_monitoring_was_set_in()
        {
            GivenSharedWork();

            var result = Subject.SetWorksMonitored(new WorksMonitoredResource { WorkIds = new List<int> { 10 }, Monitored = false, SeriesId = 2 }).Value;

            result.Should().ContainSingle(w => w.Id == 10 && w.SeriesId == 2 && !w.Monitored);
        }

        [Test]
        public void should_return_work_of_the_series_monitoring_was_set_in()
        {
            GivenSharedWork();

            var result = Subject.SetWorkMonitored(10, new WorkResource { Monitored = false, SeriesId = 2 }).Value;

            result.SeriesId.Should().Be(2);
            result.Monitored.Should().BeFalse();
        }
    }
}
