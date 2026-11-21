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

        private Work GivenWork(WorkKind kind)
        {
            var work = Builder<Work>.CreateNew()
                                    .With(e => e.Kind = kind)
                                    .With(e => e.FileState = WorkFileState.Missing)
                                    .With(e => e.Monitored = true)
                                    .With(e => e.InEdition = true)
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
    }
}
