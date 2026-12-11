using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class ChapterSearchServiceFixture : CoreTest<ChapterSearchService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Title" };
            _seriesWorks = new SeriesWorks();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(_series.Id))
                  .Returns(_series);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(() => _seriesWorks.Works);

            Mocker.GetMock<IQueueService>()
                  .Setup(s => s.GetQueue())
                  .Returns(new List<Queue.Queue>());

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));
        }

        private Work GivenWork(int id, WorkKind kind)
        {
            var work = new Work
            {
                Id = id,
                SeriesId = _series.Id,
                Kind = kind,
                Number = id,
                Monitored = true
            };

            _seriesWorks.Works.Add(work);

            return work;
        }

        private void SearchMissing()
        {
            Subject.Execute(new MissingChapterSearchCommand(_series.Id) { Trigger = CommandTrigger.Manual });
        }

        [Test]
        public void should_search_undated_missing_chapters()
        {
            var chapter = GivenWork(1, WorkKind.Chapter);

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(chapter, true, false), Times.Once());
        }

        [Test]
        public void should_not_search_missing_chapters_of_unmonitored_edition()
        {
            var wanted = GivenWork(1, WorkKind.Chapter);
            GivenWork(2, WorkKind.Chapter).InMonitoredEdition = false;

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(wanted, true, false), Times.Once());
        }

        [Test]
        public void should_only_search_unmonitored_missing_chapters_of_selected_edition()
        {
            var unmonitored = GivenWork(1, WorkKind.Chapter);
            unmonitored.Monitored = false;
            var hidden = GivenWork(2, WorkKind.Chapter);
            hidden.InEdition = false;
            hidden.InMonitoredEdition = false;

            Subject.Execute(new MissingChapterSearchCommand(_series.Id) { Monitored = false, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(unmonitored, true, false), Times.Once());
        }

        [Test]
        public void should_not_search_missing_partial_chapters()
        {
            var volume = GivenWork(21, WorkKind.Volume);
            var chapter = GivenWork(180, WorkKind.Chapter);
            var partial1 = GivenWork(1801, WorkKind.PartialChapter);
            var partial2 = GivenWork(1802, WorkKind.PartialChapter);
            volume.FileState = WorkFileState.Indirect;
            chapter.FileState = WorkFileState.Indirect;
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = partial1.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = partial2.Id });

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.VolumeSearch(It.IsAny<Work>(), It.IsAny<List<Work>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(It.IsAny<Work>(), It.IsAny<List<Work>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        private Work GivenIssueWithChapters(bool issueMonitored)
        {
            _series.SeriesType = SeriesType.Magazine;
            var issue = GivenWork(100, WorkKind.Magazine);
            issue.Monitored = issueMonitored;

            foreach (var id in new[] { 1, 2, 3 })
            {
                GivenWork(id, WorkKind.Chapter);
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = issue.Id, ChildWorkId = id });
            }

            return issue;
        }

        [Test]
        public void should_search_magazine_issue_once_for_its_chapters()
        {
            var issue = GivenIssueWithChapters(true);

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(issue, true, false), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(It.Is<Work>(w => w.Kind == WorkKind.Chapter), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_search_issue_for_chapter_of_unmonitored_issue()
        {
            var issue = GivenIssueWithChapters(false);

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(issue, true, false), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(It.Is<Work>(w => w.Kind == WorkKind.Chapter), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_search_magazine_issue_that_is_queued()
        {
            var issue = GivenIssueWithChapters(true);

            Mocker.GetMock<IQueueService>()
                  .Setup(s => s.GetQueue())
                  .Returns(new List<Queue.Queue> { new() { Works = new List<Work> { issue } } });

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_search_magazine_issue_of_the_selected_edition()
        {
            var excluded = GivenIssueWithChapters(false);
            excluded.InEdition = false;
            var selected = GivenWork(101, WorkKind.Magazine);
            selected.Monitored = false;
            _seriesWorks.Bindings.AddRange(new[] { 1, 2, 3 }.Select(id => new WorkBinding { ParentWorkId = 101, ChildWorkId = id }));

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(selected, true, false), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(excluded, It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_search_magazine_issues_of_a_chapter_split_across_them()
        {
            _series.SeriesType = SeriesType.Magazine;
            var chapter = GivenWork(1, WorkKind.Chapter);
            var issues = new[] { GivenWork(100, WorkKind.Magazine), GivenWork(101, WorkKind.Magazine) };

            for (var i = 0; i < 2; i++)
            {
                issues[i].Monitored = false;
                GivenWork(11 + i, WorkKind.PartialChapter);
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = 11 + i });
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = issues[i].Id, ChildWorkId = 11 + i });
            }

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(issues[0], true, false), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(issues[1], true, false), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(chapter, It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_search_future_chapters()
        {
            GivenWork(1, WorkKind.Chapter).ReleaseDateUtc = DateTime.UtcNow.AddDays(7);

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_search_undated_chapters_for_chronological_series()
        {
            _series.Ordering = Order.Chronological;
            var chapter = GivenWork(1, WorkKind.Chapter);

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(chapter, true, false), Times.Once());
        }

        [Test]
        public void should_search_shared_missing_chapter_once_outside_magazine()
        {
            var magazine = new Series { Id = 2, Title = "Magazine", SeriesType = SeriesType.Magazine };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(magazine.Id))
                  .Returns(magazine);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(magazine.Id))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksWithoutFiles(It.IsAny<PagingSpec<Work>>(), true, It.IsAny<HashSet<int>>()))
                  .Returns(new PagingSpec<Work>
                  {
                      Records = new List<Work>
                      {
                          new Work { Id = 809, SeriesId = magazine.Id, Kind = WorkKind.Chapter, Monitored = true },
                          new Work { Id = 809, SeriesId = _series.Id, Kind = WorkKind.Chapter, Monitored = true }
                      }
                  });

            Subject.Execute(new MissingChapterSearchCommand { Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.Is<Work>(w => w.SeriesId == _series.Id), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_filter_missing_search_by_ordering()
        {
            PagingSpec<Work> spec = null;
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksWithoutFiles(It.IsAny<PagingSpec<Work>>(), true, It.IsAny<HashSet<int>>()))
                  .Callback<PagingSpec<Work>, bool, HashSet<int>>((p, _, _) => spec = p)
                  .Returns(new PagingSpec<Work> { Records = new List<Work>() });

            Subject.Execute(new MissingChapterSearchCommand { Ordering = new List<Order> { Order.Sequential } });

            Matches(spec, Order.Sequential).Should().BeTrue();
            Matches(spec, Order.Hierarchical).Should().BeFalse();
        }

        [Test]
        public void should_filter_missing_search_by_kind()
        {
            PagingSpec<Work> spec = null;
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksWithoutFiles(It.IsAny<PagingSpec<Work>>(), true, It.IsAny<HashSet<int>>()))
                  .Callback<PagingSpec<Work>, bool, HashSet<int>>((p, _, _) => spec = p)
                  .Returns(new PagingSpec<Work> { Records = new List<Work>() });

            Subject.Execute(new MissingChapterSearchCommand { Kind = new List<WorkKind> { WorkKind.Volume } });

            Matches(spec, Order.Hierarchical, WorkKind.Volume).Should().BeTrue();
            Matches(spec, Order.Hierarchical, WorkKind.Chapter).Should().BeFalse();
        }

        [Test]
        public void should_filter_cutoff_unmet_search_by_kind()
        {
            PagingSpec<Work> spec = null;
            Mocker.GetMock<IWorkCutoffService>()
                  .Setup(s => s.WorksWhereCutoffUnmet(It.IsAny<PagingSpec<Work>>(), It.IsAny<HashSet<int>>(), It.IsAny<List<int>>()))
                  .Callback<PagingSpec<Work>, HashSet<int>, List<int>>((p, _, _) => spec = p)
                  .Returns(new PagingSpec<Work> { Records = new List<Work>() });

            Subject.Execute(new CutoffUnmetChapterSearchCommand { Kind = new List<WorkKind> { WorkKind.Chapter } });

            Matches(spec, Order.Hierarchical, WorkKind.Chapter).Should().BeTrue();
            Matches(spec, Order.Hierarchical, WorkKind.Volume).Should().BeFalse();
        }

        [Test]
        public void should_not_search_partial_chapters_for_cutoff_unmet()
        {
            PagingSpec<Work> spec = null;
            Mocker.GetMock<IWorkCutoffService>()
                  .Setup(s => s.WorksWhereCutoffUnmet(It.IsAny<PagingSpec<Work>>(), It.IsAny<HashSet<int>>(), It.IsAny<List<int>>()))
                  .Callback<PagingSpec<Work>, HashSet<int>, List<int>>((p, _, _) => spec = p)
                  .Returns(new PagingSpec<Work> { Records = new List<Work>() });

            Subject.Execute(new CutoffUnmetChapterSearchCommand());

            Matches(spec, Order.Hierarchical, WorkKind.Chapter).Should().BeTrue();
            Matches(spec, Order.Hierarchical, WorkKind.PartialChapter).Should().BeFalse();
        }

        [Test]
        public void should_filter_cutoff_unmet_search_by_ordering()
        {
            PagingSpec<Work> spec = null;
            Mocker.GetMock<IWorkCutoffService>()
                  .Setup(s => s.WorksWhereCutoffUnmet(It.IsAny<PagingSpec<Work>>(), It.IsAny<HashSet<int>>(), It.IsAny<List<int>>()))
                  .Callback<PagingSpec<Work>, HashSet<int>, List<int>>((p, _, _) => spec = p)
                  .Returns(new PagingSpec<Work> { Records = new List<Work>() });

            Subject.Execute(new CutoffUnmetChapterSearchCommand { Ordering = new List<Order> { Order.Chronological } });

            Matches(spec, Order.Chronological).Should().BeTrue();
            Matches(spec, Order.Sequential).Should().BeFalse();
        }

        private static bool Matches(PagingSpec<Work> spec, Order ordering, WorkKind kind = WorkKind.Chapter)
        {
            var work = new Work { Monitored = true, Kind = kind, Series = new Series { Ordering = ordering } };

            return spec.FilterExpressions.All(f => f.Compile()(work));
        }

        [Test]
        public void should_search_works_in_the_series_the_search_was_queued_for()
        {
            var work = new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Chapter };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(_series.Id, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { work });

            Subject.Execute(new ChapterSearchCommand(new List<int> { 10 }) { SeriesId = _series.Id });

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(work, It.IsAny<bool>(), false), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_search_issues_of_year_volume_one_by_one()
        {
            _series.SeriesType = SeriesType.Magazine;
            var yearVolume = GivenWork(2026, WorkKind.Volume);
            yearVolume.InEdition = false;
            yearVolume.InMonitoredEdition = false;
            var first = GivenWork(1, WorkKind.Magazine);
            var second = GivenWork(2, WorkKind.Magazine);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = yearVolume.Id, ChildWorkId = first.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = yearVolume.Id, ChildWorkId = second.Id });

            SearchMissing();

            Mocker.GetMock<ISearchForReleases>().Verify(v => v.VolumeSearch(It.IsAny<Work>(), It.IsAny<List<Work>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(first, true, false), Times.Once());
            Mocker.GetMock<ISearchForReleases>().Verify(v => v.WorkSearch(second, true, false), Times.Once());
        }
    }
}
