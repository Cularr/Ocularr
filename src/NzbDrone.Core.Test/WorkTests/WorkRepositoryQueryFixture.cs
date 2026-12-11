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
    public class WorkRepositoryQueryFixture : DbTest<WorkRepository, Work>
    {
        private const int PROFILE_ID = 1;

        private Series _monitoredSeries;
        private Series _unmonitoredSeries;
        private List<QualitiesBelowCutoff> _qualitiesBelowCutoff;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());

            _monitoredSeries = GivenSeries("monitored", new HashSet<int> { 10, 20 });
            _unmonitoredSeries = GivenSeries("unmonitored", new HashSet<int> { 30 });

            _qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
            {
                new QualitiesBelowCutoff(PROFILE_ID, new[] { Quality.ScanLQ.Id })
            };
        }

        private Series GivenSeries(string slug, HashSet<int> tags)
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.ForeignSeriesId = Guid.NewGuid())
                                        .With(s => s.TitleSlug = slug)
                                        .With(s => s.QualityProfileId = PROFILE_ID)
                                        .With(s => s.Tags = tags)
                                        .BuildNew();

            series.Id = Db.Insert(series).Id;

            return series;
        }

        private Work GivenWork(Series series, int releaseDays, WorkFileState fileState = WorkFileState.Missing, bool monitored = true, bool inEdition = true, int? volumeNumber = null, WorkKind kind = WorkKind.Chapter, bool? inMonitoredEdition = null)
        {
            var work = Builder<Work>.CreateNew()
                                    .With(w => w.Id = 0)
                                    .With(w => w.SeriesId = series.Id)
                                    .With(w => w.ForeignWorkId = Guid.NewGuid())
                                    .With(w => w.Kind = kind)
                                    .With(w => w.VolumeNumber = volumeNumber)
                                    .With(w => w.Monitored = monitored)
                                    .With(w => w.InEdition = inEdition)
                                    .With(w => w.InMonitoredEdition = inMonitoredEdition ?? (inEdition && series != _unmonitoredSeries))
                                    .With(w => w.FileState = fileState)
                                    .With(w => w.ReleaseDateUtc = DateTime.UtcNow.AddDays(releaseDays))
                                    .BuildNew();

            return Db.Insert(work);
        }

        private WorkFile GivenFile(Series series, Quality quality, params Work[] works)
        {
            var file = Mocker.Resolve<MediaFileRepository>().Insert(new WorkFile
            {
                SeriesId = series.Id,
                RelativePath = Guid.NewGuid().ToString(),
                Quality = new QualityModel(quality),
                Languages = new List<Language> { Language.English }
            });

            foreach (var work in works)
            {
                Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
            }

            return file;
        }

        private static PagingSpec<Work> PagingSpec()
        {
            return new PagingSpec<Work>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "ReleaseDateUtc",
                SortDirection = SortDirection.Ascending
            };
        }

        [Test]
        public void should_get_works_by_file()
        {
            var first = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            var second = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            GivenWork(_monitoredSeries, -5);

            var file = GivenFile(_monitoredSeries, Quality.ScanLQ, first, second);

            Subject.GetByWorkFileId(file.Id).Select(w => w.Id).Should().BeEquivalentTo(new[] { first.Id, second.Id });
        }

        [Test]
        public void should_get_released_works_without_files()
        {
            var missing = GivenWork(_monitoredSeries, -5);
            GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            GivenWork(_monitoredSeries, -5, WorkFileState.Indirect);
            GivenWork(_monitoredSeries, 5);

            var result = Subject.WorksWithoutFiles(PagingSpec(), true);

            result.Records.Select(w => w.Id).Should().Equal(missing.Id);
            result.TotalRecords.Should().Be(1);
        }

        [Test]
        public void should_get_undated_works_without_files()
        {
            var undated = GivenWork(_monitoredSeries, -5);
            undated.ReleaseDateUtc = null;
            Db.Update(undated);

            Subject.WorksWithoutFiles(PagingSpec(), true).Records.Select(w => w.Id).Should().Equal(undated.Id);
        }

        [Test]
        public void should_get_partially_imported_chapters_but_not_volumes_as_missing()
        {
            var partial = GivenWork(_monitoredSeries, -5, WorkFileState.Partial);
            var volume = GivenWork(_monitoredSeries, -5, WorkFileState.Partial);
            volume.Kind = WorkKind.Volume;
            Db.Update(volume);

            Subject.WorksWithoutFiles(PagingSpec(), true).Records.Select(w => w.Id).Should().Equal(partial.Id);
        }

        [Test]
        public void should_not_get_partial_chapters_as_missing()
        {
            var chapter = GivenWork(_monitoredSeries, -5);
            var part = GivenWork(_monitoredSeries, -5);
            part.Kind = WorkKind.PartialChapter;
            Db.Update(part);

            Subject.WorksWithoutFiles(PagingSpec(), true).Records.Select(w => w.Id).Should().Equal(chapter.Id);
        }

        [Test]
        public void should_get_partially_imported_magazine_issues_as_missing()
        {
            var partial = GivenWork(_monitoredSeries, -5, WorkFileState.Partial);
            partial.Kind = WorkKind.Magazine;
            Db.Update(partial);

            Subject.WorksWithoutFiles(PagingSpec(), true).Records.Select(w => w.Id).Should().Equal(partial.Id);
        }

        [TestCase(true, 2)]
        [TestCase(false, 1)]
        public void should_only_get_extras_without_files_when_including_specials(bool includeSpecials, int count)
        {
            GivenWork(_monitoredSeries, -1);
            var extra = GivenWork(_monitoredSeries, -1);
            extra.CountType = WorkCountType.Extra;
            Db.Update(extra);

            Subject.WorksWithoutFiles(PagingSpec(), includeSpecials).Records.Should().HaveCount(count);
        }

        [Test]
        public void should_get_missing_works_of_monitored_hidden_edition_but_not_of_unmonitored_edition()
        {
            var missing = GivenWork(_monitoredSeries, -5);
            var hidden = GivenWork(_monitoredSeries, -5, inEdition: false, inMonitoredEdition: true);
            GivenWork(_monitoredSeries, -5, inEdition: false);

            Subject.WorksWithoutFiles(PagingSpec(), true).Records.Select(w => w.Id).Should().BeEquivalentTo(new[] { missing.Id, hidden.Id });
        }

        [Test]
        public void should_get_cutoff_unmet_works_of_monitored_hidden_edition_but_not_of_unmonitored_edition()
        {
            var below = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            var hidden = GivenWork(_monitoredSeries, -5, WorkFileState.Direct, inEdition: false, inMonitoredEdition: true);
            var other = GivenWork(_monitoredSeries, -5, WorkFileState.Direct, inEdition: false);
            GivenFile(_monitoredSeries, Quality.ScanLQ, below);
            GivenFile(_monitoredSeries, Quality.ScanLQ, hidden);
            GivenFile(_monitoredSeries, Quality.ScanLQ, other);

            Subject.WorksWhereCutoffUnmet(PagingSpec(), _qualitiesBelowCutoff, false).Records.Select(w => w.Id).Should().BeEquivalentTo(new[] { below.Id, hidden.Id });
        }

        [Test]
        public void should_not_get_unmonitored_works_of_hidden_edition_as_missing()
        {
            var missing = GivenWork(_monitoredSeries, -5);
            GivenWork(_monitoredSeries, -5, monitored: false, inEdition: false, inMonitoredEdition: true);

            Subject.WorksWithoutFiles(PagingSpec(), true).Records.Select(w => w.Id).Should().Equal(missing.Id);
        }

        [Test]
        public void should_filter_works_without_files_by_series_tags()
        {
            var tagged = GivenWork(_monitoredSeries, -5);
            GivenWork(_unmonitoredSeries, -5);

            var result = Subject.WorksWithoutFiles(PagingSpec(), true, new HashSet<int> { 20 });

            result.Records.Select(w => w.Id).Should().Equal(tagged.Id);
        }

        [Test]
        public void should_get_works_where_cutoff_unmet()
        {
            var below = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            var met = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            GivenFile(_monitoredSeries, Quality.ScanLQ, below);
            GivenFile(_monitoredSeries, Quality.RetailLQ, met);

            var result = Subject.WorksWhereCutoffUnmet(PagingSpec(), _qualitiesBelowCutoff, false);

            result.Records.Select(w => w.Id).Should().Equal(below.Id);
            result.TotalRecords.Should().Be(1);
        }

        [TestCase(true, 2)]
        [TestCase(false, 1)]
        public void should_only_get_cutoff_unmet_extras_when_including_specials(bool includeSpecials, int count)
        {
            var work = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            var extra = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            extra.CountType = WorkCountType.Extra;
            Db.Update(extra);
            GivenFile(_monitoredSeries, Quality.ScanLQ, work);
            GivenFile(_monitoredSeries, Quality.ScanLQ, extra);

            Subject.WorksWhereCutoffUnmet(PagingSpec(), _qualitiesBelowCutoff, includeSpecials).Records.Should().HaveCount(count);
        }

        [Test]
        public void should_not_duplicate_cutoff_unmet_work_with_multiple_files()
        {
            var work = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            GivenFile(_monitoredSeries, Quality.ScanLQ, work);
            GivenFile(_monitoredSeries, Quality.ScanLQ, work);

            var result = Subject.WorksWhereCutoffUnmet(PagingSpec(), _qualitiesBelowCutoff, false);

            result.Records.Should().ContainSingle();
            result.TotalRecords.Should().Be(1);
        }

        [Test]
        public void should_filter_cutoff_unmet_by_series_tags()
        {
            var tagged = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            var untagged = GivenWork(_unmonitoredSeries, -5, WorkFileState.Direct);
            GivenFile(_monitoredSeries, Quality.ScanLQ, tagged);
            GivenFile(_unmonitoredSeries, Quality.ScanLQ, untagged);

            var result = Subject.WorksWhereCutoffUnmet(PagingSpec(), _qualitiesBelowCutoff, false, new HashSet<int> { 30 });

            result.Records.Select(w => w.Id).Should().Equal(untagged.Id);
        }

        [Test]
        public void should_get_works_of_volume_number()
        {
            var inVolume = GivenWork(_monitoredSeries, -5, volumeNumber: 2);
            GivenWork(_monitoredSeries, -5, volumeNumber: 3);
            GivenWork(_unmonitoredSeries, -5, volumeNumber: 2);

            Subject.GetWorksByVolume(_monitoredSeries.Id, 2).Select(w => w.Id).Should().Equal(inVolume.Id);
        }

        [Test]
        public void should_get_magazine_works_of_year_in_edition()
        {
            var issue = GivenWork(_monitoredSeries, -5, volumeNumber: 2025, kind: WorkKind.Magazine);
            GivenWork(_monitoredSeries, -5, volumeNumber: 2026, kind: WorkKind.Magazine);
            GivenWork(_monitoredSeries, -5, inEdition: false, volumeNumber: 2025, kind: WorkKind.Magazine);
            GivenWork(_monitoredSeries, -5, volumeNumber: 2025);

            Subject.GetYearWorks(_monitoredSeries.Id, 2025).Select(w => w.Id).Should().Equal(issue.Id);
        }

        [Test]
        public void should_get_works_with_files()
        {
            var direct = GivenWork(_monitoredSeries, -5, WorkFileState.Direct);
            var indirect = GivenWork(_monitoredSeries, -5, WorkFileState.Indirect);
            GivenWork(_monitoredSeries, -5);
            GivenWork(_unmonitoredSeries, -5, WorkFileState.Direct);

            Subject.WorksWithFiles(_monitoredSeries.Id).Select(w => w.Id).Should().BeEquivalentTo(new[] { direct.Id, indirect.Id });
        }

        [Test]
        public void should_get_works_between_dates()
        {
            var inside = GivenWork(_monitoredSeries, 1);
            GivenWork(_monitoredSeries, 10);
            GivenWork(_monitoredSeries, -10);

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), true, true)
                   .Select(w => w.Id)
                   .Should().Equal(inside.Id);
        }

        [TestCase(false, false, 2)]
        [TestCase(true, false, 2)]
        [TestCase(false, true, 3)]
        [TestCase(true, true, 4)]
        public void should_get_works_between_dates_of_monitored_or_all_editions(bool includeUnmonitored, bool includeAllEditions, int count)
        {
            var works = new List<Work>
            {
                GivenWork(_monitoredSeries, 1),
                GivenWork(_monitoredSeries, 1, inEdition: false, inMonitoredEdition: true),
                GivenWork(_monitoredSeries, 1, inEdition: false, inMonitoredEdition: false),
                GivenWork(_monitoredSeries, 1, monitored: false, inEdition: false, inMonitoredEdition: false)
            };

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), includeUnmonitored, true, includeAllEditions)
                   .Select(w => w.Id).Should().BeEquivalentTo(works.Take(count).Select(w => w.Id));
        }

        [Test]
        public void should_only_get_works_with_exact_release_date_between_dates()
        {
            var exact = GivenWork(_monitoredSeries, 1);
            exact.ReleaseDate = exact.ReleaseDateUtc.Value.ToString("yyyy-MM-dd");
            Db.Update(exact);

            var year = GivenWork(_monitoredSeries, 1);
            year.ReleaseDate = year.ReleaseDateUtc.Value.ToString("yyyy");
            Db.Update(year);

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), true, true)
                   .Select(w => w.Id)
                   .Should().Equal(exact.Id);
        }

        [Test]
        public void should_exclude_unmonitored_works_and_series_between_dates()
        {
            var monitored = GivenWork(_monitoredSeries, 1);
            GivenWork(_monitoredSeries, 1, monitored: false);
            GivenWork(_unmonitoredSeries, 1);

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), false, true)
                   .Select(w => w.Id)
                   .Should().Equal(monitored.Id);
        }

        [TestCase(true, 2)]
        [TestCase(false, 1)]
        public void should_only_get_extras_between_dates_when_including_specials(bool includeSpecials, int count)
        {
            GivenWork(_monitoredSeries, 1);
            var extra = GivenWork(_monitoredSeries, 1);
            extra.CountType = WorkCountType.Extra;
            Db.Update(extra);

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), true, includeSpecials)
                   .Should().HaveCount(count);
        }

        [Test]
        public void should_not_get_works_outside_edition_between_dates()
        {
            var inEdition = GivenWork(_monitoredSeries, 1);
            GivenWork(_monitoredSeries, 1, inEdition: false);

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), true, true)
                   .Select(w => w.Id).Should().Equal(inEdition.Id);
        }
    }
}
