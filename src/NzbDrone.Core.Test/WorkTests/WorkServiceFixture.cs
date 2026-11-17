using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkServiceFixture : CoreTest<WorkService>
    {
        private Series _series;
        private WorkFile _workFile;
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetSharingSeriesIds(It.IsAny<int>()))
                  .Returns<int>(id => new List<int> { id });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetByChildWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkBinding>());

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetByParentWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkBinding>());

            _series = Builder<Series>.CreateNew()
                                     .Build();

            _works = Builder<Work>.CreateListOfSize(2)
                                  .All()
                                  .With(w => w.SeriesId = _series.Id)
                                  .With(w => w.Monitored = true)
                                  .With(w => w.FileState = WorkFileState.Missing)
                                  .Build()
                                  .ToList();

            _workFile = Builder<WorkFile>.CreateNew()
                                         .With(f => f.SeriesId = _series.Id)
                                         .With(f => f.Works = _works)
                                         .Build();
        }

        private void GivenAutoUnmonitor(bool enabled)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters)
                  .Returns(enabled);
        }

        [Test]
        public void should_recalculate_file_state_when_file_is_deleted()
        {
            Subject.Handle(new WorkFileDeletedEvent(_workFile, DeleteMediaFileReason.MissingFromDisk));

            Mocker.GetMock<IWorkFileStateService>()
                  .Verify(v => v.Recalculate(_series.Id), Times.Once());
        }

        [Test]
        public void should_recalculate_file_state_when_file_is_added()
        {
            Subject.Handle(new WorkFileAddedEvent(_workFile));

            Mocker.GetMock<IWorkFileStateService>()
                  .Verify(v => v.Recalculate(_series.Id), Times.Once());
        }

        [Test]
        public void should_unmonitor_works_of_file_if_autoUnmonitor_is_true_and_is_not_for_an_upgrade()
        {
            GivenAutoUnmonitor(true);

            Subject.Handle(new WorkFileDeletedEvent(_workFile, DeleteMediaFileReason.Manual));

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(_works.Select(w => w.Id))), false), Times.Once());
        }

        [Test]
        public void should_unmonitor_missing_works_after_scan_if_autoUnmonitor_is_true()
        {
            GivenAutoUnmonitor(true);

            Subject.Handle(new WorkFileDeletedEvent(_workFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.HandleAsync(new SeriesScannedEvent(_series, new List<string>()));

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_if_autoUnmonitor_is_true_and_missing_work_is_replaced()
        {
            GivenAutoUnmonitor(true);

            var newWorkFile = _workFile.JsonClone();
            newWorkFile.Id = 123;
            newWorkFile.Works = _works;

            Subject.Handle(new WorkFileDeletedEvent(_workFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.Handle(new WorkFileAddedEvent(newWorkFile));
            Subject.HandleAsync(new SeriesScannedEvent(_series, new List<string>()));

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), false), Times.Never());
        }

        [TestCase(DeleteMediaFileReason.Upgrade)]
        [TestCase(DeleteMediaFileReason.ManualOverride)]
        public void should_leave_monitored_if_autoUnmonitor_is_true_and_reason_is_excluded(DeleteMediaFileReason reason)
        {
            GivenAutoUnmonitor(true);

            Subject.Handle(new WorkFileDeletedEvent(_workFile, reason));

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_leave_monitored_if_autoUnmonitor_is_false()
        {
            GivenAutoUnmonitor(false);

            Subject.Handle(new WorkFileDeletedEvent(_workFile, DeleteMediaFileReason.Manual));
            Subject.HandleAsync(new SeriesScannedEvent(_series, new List<string>()));

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<bool>()), Times.Never());
        }

        private void GivenSeriesWorkIds(params int[] ids)
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(ids.Select(id => new Work { Id = id, SeriesId = _series.Id }).ToList());
        }

        [Test]
        public void should_cascade_monitored_from_volume_to_bound_works()
        {
            var volume = new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(volume.Id))
                  .Returns(volume);

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = 11 },
                      new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = 12 },
                      new WorkBinding { ParentWorkId = 20, ChildWorkId = 13 }
                  });

            GivenSeriesWorkIds(10, 11, 12, 13, 20);

            Subject.SetWorkMonitored(volume.Id, false);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 10, 11, 12 })), false), Times.Once());
        }

        [Test]
        public void should_not_cascade_monitored_from_chapter_without_partial_chapters()
        {
            var chapter = new Work { Id = 11, SeriesId = _series.Id, Kind = WorkKind.Chapter };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(chapter.Id))
                  .Returns(chapter);

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding> { new WorkBinding { ParentWorkId = 10, ChildWorkId = 11 } });

            GivenSeriesWorkIds(10, 11);

            Subject.SetWorkMonitored(chapter.Id, true);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 11 })), true), Times.Once());
        }

        [Test]
        public void should_cascade_monitored_from_chapter_to_partial_chapters()
        {
            var chapter = new Work { Id = 11, SeriesId = _series.Id, Kind = WorkKind.Chapter };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(chapter.Id))
                  .Returns(chapter);

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { ParentWorkId = 10, ChildWorkId = 11 },
                      new WorkBinding { ParentWorkId = 11, ChildWorkId = 111 },
                      new WorkBinding { ParentWorkId = 11, ChildWorkId = 112 }
                  });

            GivenSeriesWorkIds(10, 11, 111, 112);

            Subject.SetWorkMonitored(chapter.Id, false);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 11, 111, 112 })), false), Times.Once());
        }

        [Test]
        public void should_cascade_monitored_from_volume_through_chapters_to_partial_chapters()
        {
            var volume = new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(volume.Id))
                  .Returns(volume);

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { ParentWorkId = 10, ChildWorkId = 11 },
                      new WorkBinding { ParentWorkId = 11, ChildWorkId = 111 }
                  });

            GivenSeriesWorkIds(10, 11, 111);

            Subject.SetWorkMonitored(volume.Id, true);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 10, 11, 111 })), true), Times.Once());
        }

        [Test]
        public void should_cascade_monitored_of_selected_works_to_all_bound_works()
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work>
                  {
                      new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume },
                      new Work { Id = 20, SeriesId = _series.Id, Kind = WorkKind.Chapter }
                  });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { ParentWorkId = 10, ChildWorkId = 11 },
                      new WorkBinding { ParentWorkId = 11, ChildWorkId = 111 },
                      new WorkBinding { ParentWorkId = 20, ChildWorkId = 201 }
                  });

            GivenSeriesWorkIds(10, 11, 111, 20, 201);

            Subject.SetWorkMonitored(new[] { 10, 20 }, false);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 10, 11, 20, 111, 201 })), false), Times.Once());
        }

        [Test]
        public void should_find_works_by_kind_and_decimal_number()
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<Work>
                  {
                      new Work { Id = 1, Kind = WorkKind.Chapter, Number = 7.5m },
                      new Work { Id = 2, Kind = WorkKind.Chapter, Number = 7m },
                      new Work { Id = 3, Kind = WorkKind.Volume, Number = 7.5m }
                  });

            Subject.FindWorks(_series.Id, WorkKind.Chapter, 7.5m).Select(w => w.Id).Should().Equal(1);
        }

        [Test]
        public void should_not_load_graph_for_coverage_of_plain_chapters()
        {
            _works.ForEach(w => w.Kind = WorkKind.Chapter);

            Subject.GetCoverage(_works).Units.Should().HaveCount(2);

            Mocker.GetMock<IWorkBindingRepository>()
                  .Verify(v => v.GetBySeriesId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_load_graph_for_coverage_of_volume()
        {
            var volume = new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume };
            Mocker.SetConstant<ISharedWorkNeighbourhood>(Mocker.Resolve<SharedWorkNeighbourhood>());
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<Work> { volume, _works[0], _works[1] });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = _works[0].Id },
                      new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = _works[1].Id }
                  });

            Subject.GetCoverage(new List<Work> { volume }).Units.Select(u => u.Work.Id).Should().BeEquivalentTo(_works.Select(w => w.Id));
        }

        [Test]
        public void should_monitor_chapters_bound_to_each_selected_volume()
        {
            var volumes = new List<Work>
            {
                new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume },
                new Work { Id = 20, SeriesId = _series.Id, Kind = WorkKind.Volume }
            };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(volumes);

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { SeriesId = _series.Id, ParentWorkId = 10, ChildWorkId = 11 },
                      new WorkBinding { SeriesId = _series.Id, ParentWorkId = 20, ChildWorkId = 21 },
                      new WorkBinding { SeriesId = _series.Id, ParentWorkId = 30, ChildWorkId = 31 }
                  });

            GivenSeriesWorkIds(10, 11, 20, 21, 30, 31);

            Subject.SetWorkMonitored(new[] { 10, 20 }, false);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.OrderBy(id => id).SequenceEqual(new[] { 10, 11, 20, 21 })), false), Times.Once());
        }

        [Test]
        public void should_not_cascade_when_bound_works_excluded()
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work>
                  {
                      new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume },
                      new Work { Id = 20, SeriesId = _series.Id, Kind = WorkKind.Volume }
                  });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { SeriesId = _series.Id, ParentWorkId = 10, ChildWorkId = 11 }
                  });

            Subject.SetWorkMonitored(new[] { 10, 20 }, false, false);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.Is<IEnumerable<int>>(ids => ids.OrderBy(id => id).SequenceEqual(new[] { 10, 20 })), false), Times.Once());
        }

        private void GivenVolumeWorks()
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<Work>
                  {
                      new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume, Number = 1 },
                      new Work { Id = 11, SeriesId = _series.Id, Kind = WorkKind.Chapter, Number = 1, VolumeNumber = 1 },
                      new Work { Id = 20, SeriesId = _series.Id, Kind = WorkKind.Volume, Number = 1 },
                      new Work { Id = 21, SeriesId = _series.Id, Kind = WorkKind.Chapter, Number = 2, VolumeNumber = 1 },
                      new Work { Id = 30, SeriesId = _series.Id, Kind = WorkKind.Volume, Number = 3, NumberLabel = "Special" },
                      new Work { Id = 31, SeriesId = _series.Id, Kind = WorkKind.Chapter, Number = 3 }
                  });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { SeriesId = _series.Id, ParentWorkId = 10, ChildWorkId = 11 },
                      new WorkBinding { SeriesId = _series.Id, ParentWorkId = 20, ChildWorkId = 21 },
                      new WorkBinding { SeriesId = _series.Id, ParentWorkId = 30, ChildWorkId = 31 }
                  });
        }

        [TestCase(10, new[] { 10, 11 })]
        [TestCase(20, new[] { 20, 21 })]
        [TestCase(30, new[] { 30, 31 })]
        [TestCase(11, new int[0])]
        public void should_get_works_of_volume_by_work_id(int volumeWorkId, int[] expected)
        {
            GivenVolumeWorks();

            Subject.GetVolumeWorks(_series.Id, volumeWorkId).Select(w => w.Id).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_get_magazine_works_of_year_in_edition()
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<Work>
                  {
                      new Work { Id = 1, SeriesId = _series.Id, Kind = WorkKind.Magazine, VolumeNumber = 2025, InEdition = true },
                      new Work { Id = 2, SeriesId = _series.Id, Kind = WorkKind.Magazine, VolumeNumber = 2026, InEdition = true },
                      new Work { Id = 3, SeriesId = _series.Id, Kind = WorkKind.Magazine, VolumeNumber = 2025, InEdition = false },
                      new Work { Id = 4, SeriesId = _series.Id, Kind = WorkKind.Chapter, VolumeNumber = 2025, InEdition = true }
                  });

            Subject.GetYearWorks(_series.Id, 2025).Select(w => w.Id).Should().Equal(1);
        }
    }
}
