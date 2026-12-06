using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class SharedWorkFileBackfillFixture : CoreTest<SharedWorkFileService>
    {
        private Series _series;
        private Series _other;
        private Series _magazine;
        private Work _chapter;
        private List<WorkFile> _files;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic(), Monitored = true, Added = new DateTime(2020, 1, 1) };
            _other = new Series { Id = 3, Path = @"C:\Test\Series Title Colored".AsOsAgnostic(), Monitored = true, Added = new DateTime(2021, 1, 1) };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Weekly Series Title Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine, Monitored = true };
            _chapter = new Work { Id = 823, SeriesId = 2, Kind = WorkKind.Chapter, Monitored = true };
            _files = new List<WorkFile> { GivenFile(10, _series) };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.HardLink);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => new List<Series> { _series, _other, _magazine }.Where(s => ids.Contains(s.Id)).ToList());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _files.Where(f => f.Works.Value.Any(w => ids.Contains(w.Id))).ToList());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(2))
                  .Returns(() => new SeriesWorks { Works = new List<Work> { _chapter } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(() => new List<Work> { _chapter });
        }

        private WorkFile GivenFile(int id, Series series)
        {
            return new WorkFile { Id = id, SeriesId = series.Id, RelativePath = "Series Title - c823.cbz", Works = new List<Work> { new() { Id = 823, SeriesId = series.Id } } };
        }

        private void VerifyLinkedFrom(Series series, Times times)
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.LinkWorkFile(It.Is<WorkFile>(f => f.SeriesId == 2 && f.Path == Path.Combine(series.Path, "Series Title - c823.cbz")), _magazine, It.IsAny<List<Work>>(), TransferMode.HardLink), times);
        }

        private void VerifyNotLinked()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.LinkWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<TransferMode>()), Times.Never());
        }

        private void Refresh()
        {
            Subject.Handle(new WorkInfoRefreshedEvent(_magazine, new List<Work> { _chapter }, new List<Work>(), new List<Work>()));
        }

        [Test]
        public void should_link_existing_file_when_series_newly_links_work()
        {
            Refresh();

            VerifyLinkedFrom(_series, Times.Once());
        }

        [Test]
        public void should_link_missing_files_after_scan()
        {
            Subject.Handle(new SeriesScannedEvent(_magazine, new List<string>()));

            VerifyLinkedFrom(_series, Times.Once());
        }

        [Test]
        public void should_not_backfill_when_set_to_none()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.None);

            Refresh();

            VerifyNotLinked();
        }

        [Test]
        public void should_not_backfill_unmonitored_works()
        {
            _chapter.Monitored = false;

            Refresh();

            VerifyNotLinked();
        }

        [Test]
        public void should_take_the_owner_file_when_two_series_offer_one()
        {
            _files.Insert(0, GivenFile(11, _other));

            Refresh();

            VerifyLinkedFrom(_series, Times.Once());
            VerifyLinkedFrom(_other, Times.Never());
        }

        [Test]
        public void should_not_backfill_on_refresh_of_a_newly_added_series()
        {
            _magazine.AddOptions = new AddSeriesOptions();

            Refresh();
            Subject.Handle(new SeriesScannedEvent(_magazine, new List<string>()));

            VerifyNotLinked();
        }

        [Test]
        public void should_backfill_once_the_series_was_added()
        {
            Subject.Handle(new SeriesAddCompletedEvent(_magazine));

            VerifyLinkedFrom(_series, Times.Once());
        }

        [Test]
        public void should_not_backfill_works_unmonitored_for_deleted_files()
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksMissingFromDisk(2)).Returns(new[] { 823 });

            Subject.Handle(new SeriesScannedEvent(_magazine, new List<string>()));

            VerifyNotLinked();
        }

        [Test]
        public void should_load_the_series_works_once()
        {
            var second = new Work { Id = 824, SeriesId = 2, Kind = WorkKind.Chapter, Monitored = true };
            _files.Add(new WorkFile { Id = 12, SeriesId = 1, RelativePath = "Series Title - c824.cbz", Works = new List<Work> { new() { Id = 824, SeriesId = 1 } } });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(2)).Returns(() => new SeriesWorks { Works = new List<Work> { _chapter, second } });

            Subject.Handle(new SeriesScannedEvent(_magazine, new List<string>()));

            Mocker.GetMock<IWorkService>().Verify(v => v.GetSeriesWorks(2), Times.Once());
        }
    }
}
