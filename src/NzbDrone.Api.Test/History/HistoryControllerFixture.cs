using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.History;

namespace NzbDrone.Api.Test.History
{
    [TestFixture]
    public class HistoryControllerFixture : TestBase<HistoryController>
    {
        [Test]
        public void should_get_volume_history_by_work_id()
        {
            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.GetByVolume(1, 30, null))
                  .Returns(new List<WorkHistory>());

            Subject.GetVolumeHistory(1, volumeWorkId: 30);

            Mocker.GetMock<IHistoryService>().Verify(v => v.GetByVolume(1, 30, null), Times.Once());
        }

        [Test]
        public void should_get_year_history_by_volume_number()
        {
            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.GetByYear(1, 2025, null))
                  .Returns(new List<WorkHistory>());

            Subject.GetVolumeHistory(1, volumeNumber: 2025);

            Mocker.GetMock<IHistoryService>().Verify(v => v.GetByYear(1, 2025, null), Times.Once());
        }
    }
}
