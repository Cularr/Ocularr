using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Works;

namespace NzbDrone.Api.Test.Works
{
    [TestFixture]
    public class RenameWorkControllerFixture : TestBase<RenameWorkController>
    {
        [Test]
        public void should_preview_volume_by_work_id()
        {
            Mocker.GetMock<IRenameWorkFileService>()
                  .Setup(s => s.GetRenamePreviews(1, 30))
                  .Returns(new List<RenameWorkFilePreview>());

            Subject.GetWorks(1, volumeWorkId: 30);

            Mocker.GetMock<IRenameWorkFileService>().Verify(v => v.GetRenamePreviews(1, 30), Times.Once());
        }

        [Test]
        public void should_preview_year_by_volume_number()
        {
            Mocker.GetMock<IRenameWorkFileService>()
                  .Setup(s => s.GetYearRenamePreviews(1, 2025))
                  .Returns(new List<RenameWorkFilePreview>());

            Subject.GetWorks(1, volumeNumber: 2025);

            Mocker.GetMock<IRenameWorkFileService>().Verify(v => v.GetYearRenamePreviews(1, 2025), Times.Once());
        }
    }
}
