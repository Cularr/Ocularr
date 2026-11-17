using System.Collections.Generic;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras
{
    [TestFixture]
    public class ExtraFileDeletionFixture : CoreTest<OtherExtraFileService>
    {
        [Test]
        public void should_delete_extra_file_from_its_own_series_folder()
        {
            var manga = new Series { Id = 1, Path = @"C:\Test\Manga".AsOsAgnostic() };
            var magazine = new Series { Id = 2, Path = @"C:\Test\Magazine".AsOsAgnostic() };
            var workFile = new WorkFile { Id = 5, SeriesId = magazine.Id, RelativePath = "c179.cbz" };

            Mocker.GetMock<IExtraFileRepository<OtherExtraFile>>()
                  .Setup(s => s.GetFilesByWorkFile(workFile.Id))
                  .Returns(new List<OtherExtraFile> { new OtherExtraFile { Id = 3, SeriesId = manga.Id, WorkFileId = workFile.Id, RelativePath = "c179.xml" } });

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(manga.Id)).Returns(manga);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(magazine.Id)).Returns(magazine);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(It.IsAny<string>()))
                  .Returns<string>(p => Path.GetDirectoryName(p));

            Subject.Handle(new WorkFileDeletedEvent(workFile, DeleteMediaFileReason.Manual));

            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(v => v.DeleteFile(Path.Combine(manga.Path, "c179.xml"), It.IsAny<string>()), Times.Once());

            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(v => v.DeleteFile(Path.Combine(magazine.Path, "c179.xml"), It.IsAny<string>()), Times.Never());
        }
    }
}
