using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterRepositoryTests
{
    [TestFixture]
    public class ChaptersWithoutFilesFixture : DbTest<ChapterRepository, Chapter>
    {
        private Series _monitoredSeries;
        private Series _unmonitoredSeries;
        private PagingSpec<Chapter> _pagingSpec;

        [SetUp]
        public void Setup()
        {
            _monitoredSeries = Builder<Series>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.TvRageId = RandomNumber)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = true)
                                        .With(s => s.Tags = new HashSet<int> { 10, 20 })
                                        .With(s => s.TitleSlug = "Title3")
                                        .Build();

            _unmonitoredSeries = Builder<Series>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.TvdbId = RandomNumber)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = false)
                                        .With(s => s.Tags = new HashSet<int> { 30 })
                                        .With(s => s.TitleSlug = "Title2")
                                        .Build();

            _monitoredSeries.Id = Db.Insert(_monitoredSeries).Id;
            _unmonitoredSeries.Id = Db.Insert(_unmonitoredSeries).Id;

            _pagingSpec = new PagingSpec<Chapter>
                              {
                                  Page = 1,
                                  PageSize = 10,
                                  SortKey = "ReleaseDate",
                                  SortDirection = SortDirection.Ascending
                              };

            var monitoredSeriesChapters = Builder<Chapter>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.SeriesId = _monitoredSeries.Id)
                                           .With(e => e.ChapterFileId = 0)
                                           .With(e => e.ReleaseDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .TheLast(1)
                                           .With(e => e.VolumeNumber = 0)
                                           .Build();

            var unmonitoredSeriesChapters = Builder<Chapter>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.SeriesId = _unmonitoredSeries.Id)
                                           .With(e => e.ChapterFileId = 0)
                                           .With(e => e.ReleaseDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .TheLast(1)
                                           .With(e => e.VolumeNumber = 0)
                                           .Build();

            var unreleasedChapters           = Builder<Chapter>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.SeriesId = _monitoredSeries.Id)
                                           .With(e => e.ChapterFileId = 0)
                                           .With(e => e.ReleaseDateUtc = DateTime.Now.AddDays(5))
                                           .With(e => e.Monitored = true)
                                           .Build();

            Db.InsertMany(monitoredSeriesChapters);
            Db.InsertMany(unmonitoredSeriesChapters);
            Db.InsertMany(unreleasedChapters);
        }

        private void GivenMonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == true && e.Series.Monitored == true);
        }

        private void GivenUnmonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == false || e.Series.Monitored == false);
        }

        [Test]
        public void should_get_monitored_chapters()
        {
            GivenMonitoredFilterExpression();

            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false);

            chapters.Records.Should().HaveCount(1);
        }

        [Test]
        [Ignore("Specials not implemented")]
        public void should_get_chapter_including_specials()
        {
            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, true);

            chapters.Records.Should().HaveCount(2);
        }

        [Test]
        public void should_not_include_unmonitored_chapters()
        {
            GivenMonitoredFilterExpression();

            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false);

            chapters.Records.Should().NotContain(e => e.Monitored == false);
        }

        [Test]
        public void should_not_contain_unmonitored_series()
        {
            GivenMonitoredFilterExpression();

            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false);

            chapters.Records.Should().NotContain(e => e.SeriesId == _unmonitoredSeries.Id);
        }

        [Test]
        public void should_not_return_unreleased()
        {
            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false);

            chapters.TotalRecords.Should().Be(4);
        }

        [Test]
        public void should_not_return_chapters_on_air()
        {
            var onAirChapter = Builder<Chapter>.CreateNew()
                                               .With(e => e.Id = 0)
                                               .With(e => e.SeriesId = _monitoredSeries.Id)
                                               .With(e => e.ChapterFileId = 0)
                                               .With(e => e.ReleaseDateUtc = DateTime.Now.AddMinutes(-15))
                                               .With(e => e.Monitored = true)
                                               .Build();

            Db.Insert(onAirChapter);

            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false);

            chapters.TotalRecords.Should().Be(4);
            chapters.Records.Where(e => e.Id == onAirChapter.Id).Should().BeEmpty();
        }

        [Test]
        public void should_filter_by_series_tags_when_provided()
        {
            GivenMonitoredFilterExpression();

            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false, new HashSet<int> { 10 });

            chapters.Records.Should().NotBeEmpty();
            chapters.Records.Should().OnlyContain(e => e.SeriesId == _monitoredSeries.Id);
        }

        [Test]
        public void should_filter_by_series_tags_with_unmonitored_series()
        {
            GivenUnmonitoredFilterExpression();

            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false, new HashSet<int> { 30 });

            chapters.Records.Should().OnlyContain(e => e.SeriesId == _unmonitoredSeries.Id);
        }

        [Test]
        public void should_match_no_series_when_tag_id_unknown()
        {
            GivenMonitoredFilterExpression();

            var chapters = Subject.ChaptersWithoutFiles(_pagingSpec, false, new HashSet<int> { 9999 });

            chapters.Records.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_empty_tag_list()
        {
            GivenMonitoredFilterExpression();

            var withFilter = Subject.ChaptersWithoutFiles(_pagingSpec, false, new HashSet<int>());
            var withNull = Subject.ChaptersWithoutFiles(_pagingSpec, false, null);

            withFilter.TotalRecords.Should().Be(withNull.TotalRecords);
        }
    }
}
