using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Test.Common;
using Ocularr.Api.V5.WorkFiles;

namespace NzbDrone.Api.Test.WorkFiles
{
    [TestFixture]
    public class WorkFileControllerFixture : TestBase<WorkFileController>
    {
        [Test]
        public void should_delete_each_file_with_its_own_series()
        {
            var seriesA = new NzbDrone.Core.Comic.Series { Id = 1, Path = "/comics/A" };
            var seriesB = new NzbDrone.Core.Comic.Series { Id = 2, Path = "/comics/B" };
            var fileA = new WorkFile { Id = 10, SeriesId = 1, RelativePath = "a.cbz" };
            var fileB = new WorkFile { Id = 20, SeriesId = 2, RelativePath = "b.cbz" };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFiles(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkFile> { fileA, fileB });

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(seriesA);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Returns(seriesB);

            Subject.DeleteWorkFiles(new WorkFileListResource { WorkFileIds = new List<int> { 10, 20 } });

            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(seriesA, fileA), Times.Once());
            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(seriesB, fileB), Times.Once());
            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(seriesA, fileB), Times.Never());
        }

        [Test]
        public void should_not_throw_when_no_files_found()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFiles(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkFile>());

            Subject.DeleteWorkFiles(new WorkFileListResource { WorkFileIds = new List<int>() });

            Mocker.GetMock<IDeleteMediaFiles>().Verify(v => v.DeleteWorkFile(It.IsAny<NzbDrone.Core.Comic.Series>(), It.IsAny<WorkFile>()), Times.Never());
        }
    }
}
