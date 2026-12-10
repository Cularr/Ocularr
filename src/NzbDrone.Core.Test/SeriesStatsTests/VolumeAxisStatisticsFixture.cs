using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.SeriesStatsTests
{
    [TestFixture]
    public class VolumeAxisStatisticsFixture : DbTest<SeriesStatisticsRepository, Series>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                        .With(s => s.PagesPerChapter = 30)
                                        .BuildNew();

            _series.Id = Db.Insert(_series).Id;
        }

        private Work GivenWork(WorkKind kind, bool inEdition = true, bool inMonitoredEdition = true, WorkFileState fileState = WorkFileState.Missing, bool monitored = true)
        {
            var work = Builder<Work>.CreateNew()
                                    .With(e => e.Kind = kind)
                                    .With(e => e.FileState = fileState)
                                    .With(e => e.Monitored = monitored)
                                    .With(e => e.InEdition = inEdition)
                                    .With(e => e.InMonitoredEdition = inMonitoredEdition)
                                    .With(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(-1))
                                    .With(e => e.ForeignWorkId = Guid.NewGuid())
                                    .With(e => e.SeriesId = _series.Id)
                                    .BuildNew();

            return Db.Insert(work);
        }

        private void GivenBinding(Work parent, Work child)
        {
            Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = parent.Id, ChildWorkId = child.Id });
        }

        [Test]
        public void should_count_volume_without_chapters_next_to_chapters()
        {
            var chapter = GivenWork(WorkKind.Chapter);
            GivenBinding(GivenWork(WorkKind.Volume), chapter);
            GivenWork(WorkKind.Volume);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().TotalChapterCount.Should().Be(2);
        }

        [Test]
        public void should_not_count_volumes_when_no_chapter_is_bound_to_any_volume()
        {
            GivenWork(WorkKind.Chapter);
            GivenWork(WorkKind.Volume);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().TotalChapterCount.Should().Be(1);
        }

        [Test]
        public void should_not_count_volumes_when_chapters_are_only_bound_to_issues()
        {
            var chapter = GivenWork(WorkKind.Chapter);
            GivenBinding(GivenWork(WorkKind.Magazine), chapter);
            GivenWork(WorkKind.Volume);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().TotalChapterCount.Should().Be(2);
        }

        [Test]
        public void should_count_monitored_hidden_edition_in_series_totals_but_not_in_edition_totals()
        {
            GivenWork(WorkKind.Chapter, fileState: WorkFileState.Direct);
            GivenWork(WorkKind.Chapter, inEdition: false, fileState: WorkFileState.Direct);
            GivenWork(WorkKind.Chapter, inEdition: false, inMonitoredEdition: false, fileState: WorkFileState.Direct);

            var stats = Subject.SeriesStatistics();

            stats.Sum(s => s.ChapterCount).Should().Be(2);
            stats.Sum(s => s.WorkFileCount).Should().Be(2);
            stats.Sum(s => s.EditionChapterCount).Should().Be(1);
            stats.Sum(s => s.EditionWorkFileCount).Should().Be(1);
        }

        [Test]
        public void should_count_hidden_volume_by_its_chapters_like_the_selected_edition()
        {
            var volume = GivenWork(WorkKind.Volume, inEdition: false);
            volume.ReleaseDateUtc = DateTime.UtcNow.AddDays(30);
            Db.Update(volume);
            GivenBinding(volume, GivenWork(WorkKind.Chapter, inEdition: false));
            GivenBinding(volume, GivenWork(WorkKind.Chapter, inEdition: false));

            var stats = Subject.SeriesStatistics();

            stats.Sum(s => s.TotalChapterCount).Should().Be(2);
            stats.Sum(s => s.ChapterCount).Should().Be(2);
        }

        [Test]
        public void should_count_hidden_volume_without_counted_chapters()
        {
            GivenBinding(GivenWork(WorkKind.Volume, inEdition: false), GivenWork(WorkKind.Chapter, inEdition: false, inMonitoredEdition: false));

            Subject.SeriesStatistics().Sum(s => s.TotalChapterCount).Should().Be(1);
        }

        [TestCase(true, 2)]
        [TestCase(false, 1)]
        public void should_count_hidden_volume_next_to_its_shared_chapter(bool chapterMonitored, int count)
        {
            var chapter = GivenWork(WorkKind.Chapter, monitored: chapterMonitored);
            GivenBinding(GivenWork(WorkKind.Volume, inEdition: false), chapter);

            Subject.SeriesStatistics().Sum(s => s.ChapterCount).Should().Be(count);
        }

        [Test]
        public void should_count_monitored_hidden_editions()
        {
            var selected = Db.Insert(new WorkCollection { SeriesId = _series.Id, Kind = WorkKind.Volume, Monitored = true });
            Db.Insert(new WorkCollection { SeriesId = _series.Id, Kind = WorkKind.Volume, Monitored = true });
            Db.Insert(new WorkCollection { SeriesId = _series.Id, Kind = WorkKind.Chapter, Monitored = true });
            Db.Insert(new WorkCollection { SeriesId = _series.Id, Kind = WorkKind.Volume });
            _series.SelectedCollectionId = selected.Id;
            Db.Update(_series);

            Subject.HiddenEditionsMonitored().Should().Contain(_series.Id, 2);
            Subject.HiddenEditionsMonitored(_series.Id + 1).Should().BeEmpty();
        }

        [Test]
        public void should_not_count_chapters_of_missing_selected_volume_in_edition_totals()
        {
            var volume = GivenWork(WorkKind.Volume);
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Indirect));
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Indirect));

            var stats = Subject.SeriesStatistics();

            stats.Sum(s => s.EditionWorkFileCount).Should().Be(0);
        }

        [Test]
        public void should_not_count_direct_chapters_of_missing_selected_volume_in_edition_totals()
        {
            var volume = GivenWork(WorkKind.Volume);
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Direct));
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Direct));

            var stats = Subject.SeriesStatistics();

            stats.Sum(s => s.EditionWorkFileCount).Should().Be(0);
        }

        [Test]
        public void should_count_chapters_of_held_selected_volume_in_edition_totals()
        {
            var volume = GivenWork(WorkKind.Volume, fileState: WorkFileState.Indirect);
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Indirect));
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Direct));

            var stats = Subject.SeriesStatistics();

            stats.Sum(s => s.EditionWorkFileCount).Should().Be(2);
        }

        [Test]
        public void should_not_count_chapters_of_missing_selected_volume_in_series_totals()
        {
            var volume = GivenWork(WorkKind.Volume);
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Indirect));
            GivenBinding(volume, GivenWork(WorkKind.Chapter, fileState: WorkFileState.Indirect));

            var stats = Subject.SeriesStatistics();

            stats.Sum(s => s.WorkFileCount).Should().Be(0);
        }
    }
}
