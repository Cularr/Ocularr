using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class SharedWorkQueryFixture : DbTest<WorkRepository, Work>
    {
        private Series _series;
        private Series _magazine;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());

            _series = GivenSeries("series-title");
            _magazine = GivenSeries("weekly-series-title-magazine");
        }

        private Series GivenSeries(string slug)
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.ForeignSeriesId = Guid.NewGuid())
                                        .With(s => s.TitleSlug = slug)
                                        .With(s => s.Tags = new HashSet<int>())
                                        .BuildNew();

            series.Id = Db.Insert(series).Id;

            return series;
        }

        private Work GivenSharedWork(int releaseDays, bool monitoredInSeries, bool monitoredInMagazine, DateTime? searchedInMagazine = null)
        {
            var work = Builder<Work>.CreateNew()
                                    .With(w => w.Id = 0)
                                    .With(w => w.SeriesId = _series.Id)
                                    .With(w => w.ForeignWorkId = Guid.NewGuid())
                                    .With(w => w.Kind = WorkKind.Chapter)
                                    .With(w => w.Monitored = monitoredInSeries)
                                    .With(w => w.InEdition = true)
                                    .With(w => w.FileState = WorkFileState.Missing)
                                    .With(w => w.ReleaseDate = DateTime.UtcNow.AddDays(releaseDays).ToString("yyyy-MM-dd"))
                                    .With(w => w.ReleaseDateUtc = DateTime.UtcNow.AddDays(releaseDays))
                                    .BuildNew();

            work = Db.Insert(work);

            Subject.InsertLinks(new[] { new Work { Id = work.Id, SeriesId = _magazine.Id, Monitored = monitoredInMagazine, LastSearchTime = searchedInMagazine } });

            return work;
        }

        [Test]
        public void should_get_shared_work_between_dates_once_when_monitored_in_another_series()
        {
            var work = GivenSharedWork(1, false, true);

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), false, true)
                   .Select(w => w.Id).Should().Equal(work.Id);

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), true, true)
                   .Select(w => (w.Id, w.SeriesId)).Should().BeEquivalentTo(new[] { (work.Id, _series.Id), (work.Id, _magazine.Id) });
        }

        [Test]
        public void should_sort_missing_works_by_last_search_time_of_their_series()
        {
            var later = GivenSharedWork(-2, true, true, DateTime.UtcNow);
            var earlier = GivenSharedWork(-1, true, true, DateTime.UtcNow.AddDays(-1));

            var paging = new PagingSpec<Work>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "works.lastSearchTime",
                SortDirection = SortDirection.Ascending
            };
            paging.FilterExpressions.Add(w => w.SeriesId == _magazine.Id);

            Subject.WorksWithoutFiles(paging, true).Records.Select(w => w.Id).Should().Equal(earlier.Id, later.Id);
        }

        [Test]
        public void should_get_works_of_a_file_as_seen_from_the_file_series()
        {
            var work = GivenSharedWork(-1, true, false);
            Subject.SetFields(new Work { Id = work.Id, SeriesId = _series.Id, VolumeNumber = 84 }, w => w.VolumeNumber);
            Subject.SetFields(new Work { Id = work.Id, SeriesId = _magazine.Id, VolumeNumber = 2016 }, w => w.VolumeNumber);

            var file = Mocker.Resolve<MediaFileRepository>().Insert(new WorkFile
            {
                SeriesId = _magazine.Id,
                RelativePath = "WSTM 2016-20.cbz",
                Quality = new QualityModel(Quality.ScanLQ),
                Languages = new List<Language> { Language.English }
            });
            Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });

            Subject.GetByWorkFileId(file.Id).Single().VolumeNumber.Should().Be(2016);
            Mocker.Resolve<MediaFileRepository>().Get(file.Id).Works.Value.Single().VolumeNumber.Should().Be(2016);
        }

        [Test]
        public void should_get_works_by_id_as_seen_from_a_series()
        {
            var work = GivenSharedWork(-1, true, false);
            GivenSharedWork(-1, true, false);

            Subject.GetBySeriesId(_magazine.Id, new[] { work.Id }).Should().ContainSingle(w => w.Id == work.Id && w.SeriesId == _magazine.Id && !w.Monitored);
        }

        [Test]
        public void should_throw_when_a_work_is_not_linked_to_the_series()
        {
            var work = GivenSharedWork(-1, true, false);

            Assert.Throws<ApplicationException>(() => Subject.GetBySeriesId(_magazine.Id, new[] { work.Id, work.Id + 100 }));
        }

        private void GivenFile(Series series, Work work, Quality quality)
        {
            var file = Mocker.Resolve<MediaFileRepository>().Insert(new WorkFile
            {
                SeriesId = series.Id,
                RelativePath = $"{series.TitleSlug} {quality.Id}.cbz",
                Quality = new QualityModel(quality),
                Languages = new List<Language> { Language.English }
            });
            Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
        }

        private List<int> CutoffUnmetSeriesIds()
        {
            var below = new List<QualitiesBelowCutoff> { new QualitiesBelowCutoff(_series.QualityProfileId, new[] { Quality.ScanLQ.Id }) };
            var paging = new PagingSpec<Work> { Page = 1, PageSize = 10, SortKey = "works.id", SortDirection = SortDirection.Ascending };

            return Subject.WorksWhereCutoffUnmet(paging, below, false).Records.Select(w => w.SeriesId).ToList();
        }

        [Test]
        public void should_judge_cutoff_by_the_own_file_of_each_series()
        {
            var work = GivenSharedWork(-1, true, true);
            Subject.SetFields(new Work { Id = work.Id, SeriesId = _series.Id, FileState = WorkFileState.Direct }, w => w.FileState);
            GivenFile(_series, work, Quality.ScanLQ);
            GivenFile(_magazine, work, Quality.RetailLQ);

            CutoffUnmetSeriesIds().Should().Equal(_series.Id);
        }

        [Test]
        public void should_judge_cutoff_by_the_shared_file_when_the_series_has_none()
        {
            var work = GivenSharedWork(-1, true, true);
            Subject.SetFields(new Work { Id = work.Id, SeriesId = _series.Id, FileState = WorkFileState.Direct }, w => w.FileState);
            GivenFile(_series, work, Quality.ScanLQ);

            CutoffUnmetSeriesIds().Should().BeEquivalentTo(new[] { _series.Id, _magazine.Id });
        }
    }
}
