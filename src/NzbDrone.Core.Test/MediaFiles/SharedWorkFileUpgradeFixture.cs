using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class SharedWorkFileUpgradeFixture : CoreTest<SharedWorkFileService>
    {
        private Series _series;
        private Series _magazine;
        private Work _chapter;
        private WorkFile _imported;
        private WorkFile _copy;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic(), Monitored = true };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Weekly Series Title Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine, Monitored = true };
            _chapter = new Work { Id = 823, SeriesId = 1, Kind = WorkKind.Chapter };
            _imported = new WorkFile { Id = 10, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Works = new List<Work> { _chapter } };
            _copy = new WorkFile { Id = 11, SeriesId = 2, RelativePath = "Series Title Magazine - Series Title 823.cbz", Works = new List<Work> { _chapter } };
            _localWork = new LocalWork { Series = _series, Works = new List<Work> { _chapter } };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.HardLink);

            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkLink> { new() { WorkId = 823, SeriesId = 1, Monitored = true }, new() { WorkId = 823, SeriesId = 2, Monitored = true } });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => new List<Series> { _series, _magazine }.Where(s => ids.Contains(s.Id)).ToList());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns(new List<WorkFile> { _imported, _copy });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(2))
                  .Returns(new SeriesWorks { Works = new List<Work> { new() { Id = 823, SeriesId = 2, Kind = WorkKind.Chapter } } });
        }

        private void Import()
        {
            Subject.Handle(new ChapterImportedEvent(_localWork, _imported, new List<DeletedWorkFile>(), true, null));
        }

        private void VerifyNotLinked()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.LinkWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<TransferMode>()), Times.Never());
        }

        [Test]
        public void should_relink_replaced_copy_to_the_new_file()
        {
            _localWork.ReplacedCopies.Add(_copy);

            Import();

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Verify(v => v.Relink(_imported, Path.Combine(_series.Path, "Series Title - c823.cbz"), _copy, ".cbz"), Times.Once());
            VerifyNotLinked();
        }

        [Test]
        public void should_give_replaced_copy_the_extension_of_the_new_file()
        {
            _imported.RelativePath = "Series Title - c823.cbr";
            _localWork.ReplacedCopies.Add(_copy);

            Import();

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Verify(v => v.Relink(_imported, Path.Combine(_series.Path, "Series Title - c823.cbr"), _copy, ".cbr"), Times.Once());
        }

        [Test]
        public void should_not_link_into_series_that_kept_its_copy()
        {
            Import();

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Verify(v => v.Relink(It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<WorkFile>(), It.IsAny<string>()), Times.Never());
            VerifyNotLinked();
        }
    }
}
