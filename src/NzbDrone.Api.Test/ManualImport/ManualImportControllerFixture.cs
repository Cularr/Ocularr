using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.ManualImport;

namespace NzbDrone.Api.Test.ManualImport
{
    [TestFixture]
    public class ManualImportControllerFixture : TestBase<ManualImportController>
    {
        [Test]
        public void should_get_files_of_volume_by_work_id()
        {
            Mocker.GetMock<IManualImportService>()
                  .Setup(s => s.GetMediaFiles(1, 30))
                  .Returns(new List<ManualImportItem>());

            Subject.GetMediaFiles(null, 1, volumeWorkId: 30);

            Mocker.GetMock<IManualImportService>().Verify(v => v.GetMediaFiles(1, 30), Times.Once());
        }

        [Test]
        public void should_get_files_of_year_by_volume_number()
        {
            Mocker.GetMock<IManualImportService>()
                  .Setup(s => s.GetYearMediaFiles(1, 2025))
                  .Returns(new List<ManualImportItem>());

            Subject.GetMediaFiles(null, 1, volumeNumber: 2025);

            Mocker.GetMock<IManualImportService>().Verify(v => v.GetYearMediaFiles(1, 2025), Times.Once());
        }
    }
}
