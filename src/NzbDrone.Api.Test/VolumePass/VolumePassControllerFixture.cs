using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;
using Ocularr.Api.V1.VolumePass;

namespace NzbDrone.Api.Test.VolumePass
{
    [TestFixture]
    public class VolumePassControllerFixture : TestBase<VolumePassController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<NzbDrone.Core.Comic.Series> { new() { Id = 1 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(1))
                  .Returns(new List<Work>
                  {
                      new() { Id = 10, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = false },
                      new() { Id = 20, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = true },
                      new() { Id = 30, SeriesId = 1, Kind = WorkKind.Volume, Number = 2, NumberLabel = "Special", InEdition = true }
                  });
        }

        private void Pass(VolumeResource volume)
        {
            Subject.UpdateAll(new VolumePassResource
            {
                Series = new List<VolumePassSeriesResource> { new() { Id = 1, Volumes = new List<VolumeResource> { volume } } }
            });
        }

        [TestCase(20)]
        [TestCase(30)]
        public void should_set_volume_monitored_by_work_id(int volumeWorkId)
        {
            Pass(new VolumeResource { WorkId = volumeWorkId, VolumeNumber = 1, Monitored = true });

            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(volumeWorkId, true, 1), Times.Once());
            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(It.Is<int>(id => id != volumeWorkId), It.IsAny<bool>(), It.IsAny<int?>()), Times.Never());
        }

        [Test]
        public void should_not_set_volume_monitored_by_volume_number()
        {
            Pass(new VolumeResource { VolumeNumber = 1, Monitored = true });

            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<int?>()), Times.Never());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_unmonitor_hidden_editions_without_changing_work_flags(bool changed)
        {
            Mocker.GetMock<IEditionMonitoredService>().Setup(s => s.UnmonitorHiddenEditions(It.IsAny<NzbDrone.Core.Comic.Series>())).Returns(changed);

            Subject.UpdateAll(new VolumePassResource
            {
                Series = new List<VolumePassSeriesResource> { new() { Id = 1 } },
                MonitoringOptions = new MonitoringOptionsResource { Monitor = MonitorTypes.UnmonitorHiddenEditions }
            });

            Mocker.GetMock<IEditionMonitoredService>().Verify(v => v.UnmonitorHiddenEditions(It.Is<NzbDrone.Core.Comic.Series>(s => s.Id == 1)), Times.Once());
            Mocker.GetMock<IWorkMonitoredService>().Verify(v => v.SetWorkMonitoredStatus(It.IsAny<NzbDrone.Core.Comic.Series>(), It.IsAny<MonitoringOptions>()), Times.Never());
            Mocker.GetMock<IApplyEditionProfileService>().Verify(v => v.SwitchToManualIfEditionsDiffer(It.IsAny<NzbDrone.Core.Comic.Series>()), changed ? Times.Once() : Times.Never());
        }
    }
}
