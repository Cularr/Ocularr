using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class SharedWorkFileTransferFixture : CoreTest<SharedWorkFileTransfer>
    {
        private Series _holder;
        private List<WorkFile> _files;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            _holder = new Series { Id = 2 };
            _files = new List<WorkFile>();
            _seriesWorks = new SeriesWorks();

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _files.Where(f => f.Works.Value.Any(w => ids.Contains(w.Id))).ToList());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(() => _seriesWorks);
        }

        private void GivenFile(int seriesId, int? part, int? total, params int[] workIds)
        {
            _files.Add(new WorkFile
            {
                Id = _files.Count + 1,
                SeriesId = seriesId,
                IsChapterPart = part.HasValue,
                ChapterPart = part,
                ChapterPartTotal = total,
                Works = workIds.Select(id => new Work { Id = id }).ToList()
            });
        }

        private void GivenLinkedSeries(params (Series Series, bool Monitored)[] linked)
        {
            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => linked.SelectMany(l => ids.Select(id => new WorkLink { SeriesId = l.Series.Id, WorkId = id, Monitored = l.Monitored })).ToList());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => linked.Select(l => l.Series).Where(x => ids.Contains(x.Id)).ToList());
        }

        private bool Holds(params int[] workIds)
        {
            return Subject.HoldsFile(new List<Series> { _holder }, workIds.ToList());
        }

        [Test]
        public void should_hold_when_own_file_covers_every_work()
        {
            GivenFile(2, null, null, 1, 2, 3);

            Holds(1, 2, 3).Should().BeTrue();
        }

        [Test]
        public void should_not_hold_when_own_files_cover_only_some_works()
        {
            GivenFile(2, null, null, 1);

            Holds(1, 2, 3).Should().BeFalse();
        }

        [Test]
        public void should_not_hold_with_an_incomplete_chapter_part_set()
        {
            GivenFile(2, 1, 2, 1);

            Holds(1).Should().BeFalse();
        }

        [Test]
        public void should_hold_with_a_complete_chapter_part_set()
        {
            GivenFile(2, 1, 2, 1);
            GivenFile(2, 2, 2, 1);

            Holds(1).Should().BeTrue();
        }

        [Test]
        public void should_hold_when_own_file_covers_a_containing_work()
        {
            _seriesWorks.Works = new List<Work> { new() { Id = 1 }, new() { Id = 900, Kind = WorkKind.Magazine } };
            _seriesWorks.Bindings = new List<WorkBinding> { new() { ParentWorkId = 900, ChildWorkId = 1 } };
            GivenFile(2, null, null, 900);

            Holds(1).Should().BeTrue();
        }

        [Test]
        public void should_hold_when_own_files_cover_every_contained_work()
        {
            _seriesWorks.Works = new List<Work> { new() { Id = 50, Kind = WorkKind.Volume }, new() { Id = 1 }, new() { Id = 2 } };
            _seriesWorks.Bindings = new List<WorkBinding> { new() { ParentWorkId = 50, ChildWorkId = 1 }, new() { ParentWorkId = 50, ChildWorkId = 2 } };
            GivenFile(2, null, null, 1);
            GivenFile(2, null, null, 2);

            Holds(50).Should().BeTrue();
        }

        [Test]
        public void should_not_hold_when_own_files_cover_only_some_contained_works()
        {
            _seriesWorks.Works = new List<Work> { new() { Id = 50, Kind = WorkKind.Volume }, new() { Id = 1 }, new() { Id = 2 } };
            _seriesWorks.Bindings = new List<WorkBinding> { new() { ParentWorkId = 50, ChildWorkId = 1 }, new() { ParentWorkId = 50, ChildWorkId = 2 } };
            GivenFile(2, null, null, 1);

            Holds(50).Should().BeFalse();
        }

        [Test]
        public void should_not_hold_without_files_in_a_cyclic_graph()
        {
            _seriesWorks.Works = new List<Work> { new() { Id = 1 }, new() { Id = 2 } };
            _seriesWorks.Bindings = new List<WorkBinding> { new() { ParentWorkId = 1, ChildWorkId = 2 }, new() { ParentWorkId = 2, ChildWorkId = 1 } };

            Holds(1).Should().BeFalse();
        }

        [Test]
        public void should_not_hold_with_an_incomplete_containing_work()
        {
            _seriesWorks.Works = new List<Work> { new() { Id = 1 }, new() { Id = 900, Kind = WorkKind.Magazine } };
            _seriesWorks.Bindings = new List<WorkBinding> { new() { ParentWorkId = 900, ChildWorkId = 1 } };
            GivenFile(2, 1, 2, 900);

            Holds(1).Should().BeFalse();
        }

        [Test]
        public void should_not_hold_chapter_parts_the_source_shows_incomplete()
        {
            GivenFile(2, 1, null, 1);
            GivenFile(2, 2, null, 1);

            var source = new WorkFile { IsChapterPart = true, ChapterPart = 3, ChapterPartTotal = 3 };

            Subject.HoldsFile(new List<Series> { _holder }, new List<int> { 1 }, source).Should().BeFalse();
        }

        [Test]
        public void should_hold_chapter_parts_that_include_the_source_part()
        {
            GivenFile(2, 1, 2, 1);
            GivenFile(2, 2, 2, 1);

            var source = new WorkFile { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2 };

            Subject.HoldsFile(new List<Series> { _holder }, new List<int> { 1 }, source).Should().BeTrue();
        }

        [Test]
        public void should_not_count_files_of_other_series()
        {
            GivenFile(1, null, null, 1);

            Holds(1).Should().BeFalse();
        }

        [Test]
        public void should_hold_chapter_parts_without_declared_totals()
        {
            GivenFile(2, 1, null, 1);
            GivenFile(2, 2, null, 1);

            Holds(1).Should().BeTrue();
        }

        [Test]
        public void should_not_hold_chapter_parts_of_different_releases()
        {
            GivenFile(2, 1, 2, 1);
            GivenFile(2, 2, 2, 1);
            _files[0].ReleaseGroup = "A";
            _files[1].ReleaseGroup = "B";

            Holds(1).Should().BeFalse();
        }

        [Test]
        public void should_not_hold_for_link_of_unmonitored_edition()
        {
            GivenLinkedSeries((_holder, true));
            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkLink> { new WorkLink { SeriesId = _holder.Id, WorkId = 1, Monitored = true, InMonitoredEdition = false } });

            Subject.FindHolders(new Series { Id = 1 }, new List<int> { 1 }).Should().BeEmpty();
        }

        [Test]
        public void should_not_hold_for_unmonitored_link()
        {
            GivenLinkedSeries((_holder, false));

            Subject.FindHolders(new Series { Id = 1 }, new List<int> { 1 }).Should().BeEmpty();
        }

        [Test]
        public void should_allow_monitored_magazine_last()
        {
            var magazine = new Series { Id = 3, SeriesType = SeriesType.Magazine, Added = System.DateTime.UtcNow.AddDays(-1) };
            var unmonitored = new Series { Id = 4, Added = System.DateTime.UtcNow.AddDays(-2) };
            _holder.Added = System.DateTime.UtcNow;
            GivenLinkedSeries((magazine, true), (unmonitored, false), (_holder, true));

            Subject.FindHolders(new Series { Id = 1 }, new List<int> { 1 }).Select(s => s.Id).Should().Equal(2, 3);
        }

        [Test]
        public void should_plan_hand_over_to_series_when_only_magazine_holds()
        {
            var magazine = new Series { Id = 3, SeriesType = SeriesType.Magazine };
            GivenLinkedSeries((magazine, true), (_holder, true));
            GivenFile(3, null, null, 1);

            var file = new WorkFile { Id = 9, SeriesId = 1, Works = new List<Work> { new() { Id = 1 } } };

            var plan = Subject.PlanHandOver(new Series { Id = 1 }, new[] { file });

            plan.Should().ContainKey(9);
            plan[9].Holder.Should().BeSameAs(_holder);
        }

        [Test]
        public void should_keep_the_file_path_when_a_move_fails()
        {
            var series = new Series { Id = 1, Path = "/comics/Series Title" };
            var workFile = new WorkFile { Id = 9, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Series = series };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new() { Id = 823, SeriesId = 2 } });

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(workFile, _holder))
                  .Callback<WorkFile, Series>((f, s) =>
                  {
                      f.RelativePath = "Series Title Magazine - Series Title 823.cbz";
                      f.Series = s;
                  })
                  .Throws(new System.IO.IOException("disk full"));

            Subject.Move(series, _holder, workFile, new List<int> { 823 }, new List<WorkFileWork>()).Should().BeNull();

            workFile.RelativePath.Should().Be("Series Title - c823.cbz");
            workFile.Series.Value.Should().BeSameAs(series);
            Mocker.GetMock<IMoveWorkFiles>().Verify(v => v.MoveWorkFile(workFile, _holder), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_move_when_target_lost_the_works()
        {
            var series = new Series { Id = 1, Path = "/comics/Series Title" };
            var workFile = new WorkFile { Id = 9, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Series = series };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Throws(new System.ApplicationException("Expected query to return 1 rows but returned 0"));

            Subject.Move(series, _holder, workFile, new List<int> { 823 }, new List<WorkFileWork>()).Should().BeNull();

            Mocker.GetMock<IMoveWorkFiles>().Verify(v => v.MoveWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_own_the_file_in_the_target_after_a_move()
        {
            var series = new Series { Id = 1, Path = "/comics/Series Title" };
            var workFile = new WorkFile { Id = 9, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Series = series };
            _holder.Path = "/comics/Weekly Series Title Magazine";

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new() { Id = 823, SeriesId = 2 } });

            Mocker.GetMock<NzbDrone.Core.Extras.Metadata.Files.IMetadataFileService>().Setup(s => s.GetFilesByWorkFile(9)).Returns(new List<NzbDrone.Core.Extras.Metadata.Files.MetadataFile>());
            Mocker.GetMock<NzbDrone.Core.Extras.Others.IOtherExtraFileService>().Setup(s => s.GetFilesByWorkFile(9)).Returns(new List<NzbDrone.Core.Extras.Others.OtherExtraFile>());

            Subject.Move(series, _holder, workFile, new List<int> { 823 }, new List<WorkFileWork>()).Should().NotBeNull();

            workFile.Series.Value.Should().BeSameAs(_holder);
        }

        [Test]
        public void should_finish_when_the_source_series_folder_is_gone()
        {
            var series = new Series { Id = 1, Path = "/comics/Series Title" };

            Subject.Finish(series, new List<WorkFileTransfer> { new(_holder, new RenamedWorkFile { WorkFile = new WorkFile() }) });

            Mocker.GetMock<NzbDrone.Common.Disk.IDiskProvider>().Verify(v => v.RemoveEmptySubfolders(series.Path), Times.Never());
            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(_holder.Id), Times.Once());
        }
    }
}
