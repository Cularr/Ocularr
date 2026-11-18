using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.WorkFiles;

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

            Mocker.GetMock<IDeleteSharedWorkFiles>()
                  .Verify(v => v.Delete(It.Is<List<SeriesFileGroup>>(g => g.Count == 2 && g[0].Series == seriesA && g[0].Files.Single() == fileA && g[1].Series == seriesB && g[1].Files.Single() == fileB), false, It.Is<ICollection<int>>(ids => ids.Contains(1) && ids.Contains(2))), Times.Once());
        }

        [Test]
        public void should_not_throw_when_no_files_found()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFiles(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkFile>());

            Subject.DeleteWorkFiles(new WorkFileListResource { WorkFileIds = new List<int>() });

            Mocker.GetMock<IDeleteSharedWorkFiles>().Verify(v => v.Delete(It.IsAny<List<SeriesFileGroup>>(), It.IsAny<bool>(), It.IsAny<ICollection<int>>()), Times.Never());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_pass_delete_linked_for_a_single_file(bool deleteLinked)
        {
            var series = new NzbDrone.Core.Comic.Series { Id = 1, Path = "/comics/A" };
            var file = new WorkFile { Id = 10, SeriesId = 1, RelativePath = "a.cbz" };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.Get(10)).Returns(file);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(series);

            Subject.DeleteWorkFile(10, deleteLinked);

            Mocker.GetMock<IDeleteSharedWorkFiles>().Verify(v => v.Delete(series, file, deleteLinked, null), Times.Once());
        }
    }
}
