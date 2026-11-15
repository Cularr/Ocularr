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
    }
}
