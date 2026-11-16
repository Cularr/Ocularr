using System.Collections.Generic;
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
            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(10, It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_include_bound_works_by_default()
        {
            Subject.SetWorksMonitored(new WorksMonitoredResource { WorkIds = new List<int> { 10, 20 }, Monitored = true });

            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(new List<int> { 10, 20 }, true, true), Times.Once());
        }
    }
}
