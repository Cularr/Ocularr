using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.HistoryTests
{
    [TestFixture]
    public class HistoryRepositoryFixture : DbTest<HistoryRepository, WorkHistory>
    {
        private Series _series1;
        private Series _series2;

        [SetUp]
        public void Setup()
        {
            _series1 = Builder<Series>.CreateNew()
                                      .With(s => s.Id = 7)
                                      .Build();

            _series2 = Builder<Series>.CreateNew()
                                      .With(s => s.Id = 8)
                                      .Build();
        }

        [Test]
        public void should_read_write_dictionary()
        {
            var history = Builder<WorkHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel())
                .BuildNew();

            history.Data.Add("key1", "value1");
            history.Data.Add("key2", "value2");

            Subject.Insert(history);

            StoredModel.Data.Should().HaveCount(2);
        }

        [Test]
        public void should_get_download_history()
        {
            var historyBluray = Builder<WorkHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.HybridHQ))
                .With(c => c.SeriesId = 12)
                .With(c => c.EventType = WorkHistoryEventType.Grabbed)
                .BuildNew();

            var historyDvd = Builder<WorkHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.RetailLQ))
                .With(c => c.SeriesId = 12)
                .With(c => c.EventType = WorkHistoryEventType.Grabbed)
             .BuildNew();

            Subject.Insert(historyBluray);
            Subject.Insert(historyDvd);

            var downloadHistory = Subject.FindDownloadHistory(12, new QualityModel(Quality.HybridHQ));

            downloadHistory.Should().HaveCount(1);
        }

        private WorkHistory GivenHistory(int workId, string downloadId, WorkHistoryEventType eventType)
        {
            var history = Builder<WorkHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.ScanHQ))
                .With(c => c.WorkId = workId)
                .With(c => c.DownloadId = downloadId)
                .With(c => c.EventType = eventType)
                .BuildNew();

            return Subject.Insert(history);
        }

        [Test]
        public void should_ignore_retag_for_most_recent_history()
        {
            var grab = GivenHistory(1, "DOWNLOAD", WorkHistoryEventType.Grabbed);
            var retag = GivenHistory(1, null, WorkHistoryEventType.WorkFileRetagged);

            retag.Date = grab.Date.AddHours(1);
            Subject.Update(retag);

            Subject.MostRecentForWork(1).Id.Should().Be(grab.Id);
        }

        [Test]
        public void should_find_every_imported_grab_for_work()
        {
            var olderGrab = GivenHistory(1, "IMPORTED", WorkHistoryEventType.Grabbed);
            var import = GivenHistory(1, "IMPORTED", WorkHistoryEventType.DownloadFolderImported);
            GivenHistory(1, "NOT_IMPORTED", WorkHistoryEventType.Grabbed);

            var importedGrabs = Subject.FindImportedGrabs(1);

            importedGrabs.Should().ContainSingle();
            importedGrabs[0].Grabbed.Id.Should().Be(olderGrab.Id);
            importedGrabs[0].Imported.Id.Should().Be(import.Id);
        }

        [Test]
        public void should_pair_grab_with_newest_import_of_its_download()
        {
            GivenHistory(1, "DOWNLOAD", WorkHistoryEventType.Grabbed);
            var olderImport = GivenHistory(1, "DOWNLOAD", WorkHistoryEventType.DownloadFolderImported);
            var newerImport = GivenHistory(1, "DOWNLOAD", WorkHistoryEventType.DownloadFolderImported);

            olderImport.Date = newerImport.Date.AddHours(-1);
            Subject.Update(olderImport);

            var importedGrabs = Subject.FindImportedGrabs(1);

            importedGrabs.Should().ContainSingle();
            importedGrabs[0].Imported.Id.Should().Be(newerImport.Id);
        }

        [Test]
        public void should_not_find_grab_imported_for_another_work()
        {
            GivenHistory(1, "DOWNLOAD", WorkHistoryEventType.Grabbed);
            GivenHistory(2, "DOWNLOAD", WorkHistoryEventType.DownloadFolderImported);

            Subject.FindImportedGrabs(1).Should().BeEmpty();
        }

        [Test]
        public void should_pair_grab_and_import_without_download_id()
        {
            GivenHistory(1, null, WorkHistoryEventType.Grabbed);
            GivenHistory(1, null, WorkHistoryEventType.DownloadFolderImported);

            Subject.FindImportedGrabs(1).Should().ContainSingle();
        }

        [Test]
        public void should_delete_history_items_by_seriesId()
        {
            var items = Builder<WorkHistory>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.SeriesId = _series2.Id)
                .TheRest()
                .With(c => c.SeriesId = _series1.Id)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.HybridHQ))
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.EventType = WorkHistoryEventType.Grabbed)
                .BuildListOfNew();

            Db.InsertMany(items);

            Subject.DeleteForSeries(new List<int> { _series1.Id });

            var dbItems = Subject.All();
            var removedItems = dbItems.Where(h => h.SeriesId == _series1.Id);
            var nonRemovedItems = dbItems.Where(h => h.SeriesId == _series2.Id);

            removedItems.Should().HaveCount(0);
            nonRemovedItems.Should().HaveCount(1);
        }

        private (Series Series, Work Volume, Work Chapter, Work Other, Work OtherChapter) GivenVolumeHistory(string label)
        {
            var series = Db.Insert(new Series { Title = "Volumes", CleanTitle = "volumes", SortTitle = "volumes", TitleSlug = "volumes", Path = "/series/volumes", ForeignSeriesId = Guid.NewGuid(), QualityProfileId = 1 });

            Work Add(WorkKind kind, decimal? number, string numberLabel) => Db.Insert(new Work { SeriesId = series.Id, ForeignWorkId = Guid.NewGuid(), Kind = kind, Number = number, NumberLabel = numberLabel, VolumeNumber = 1, Title = "w", Monitored = true });

            var volume = Add(WorkKind.Volume, 1, label);
            var chapter = Add(WorkKind.Chapter, 1, null);
            var other = Add(WorkKind.Volume, 1, null);
            var otherChapter = Add(WorkKind.Chapter, 2, null);

            Db.Insert(new WorkBinding { SeriesId = series.Id, ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
            Db.Insert(new WorkBinding { SeriesId = series.Id, ParentWorkId = other.Id, ChildWorkId = otherChapter.Id });

            foreach (var work in new[] { volume, chapter, other, otherChapter })
            {
                Db.Insert(new WorkHistory { SeriesId = series.Id, WorkId = work.Id, SourceTitle = "test", Date = DateTime.UtcNow, Quality = new QualityModel(Quality.ScanMQ), EventType = WorkHistoryEventType.Grabbed, Languages = new List<Language> { Language.English } });
            }

            return (series, volume, chapter, other, otherChapter);
        }

        [Test]
        public void should_get_history_of_magazine_works_of_year()
        {
            var series = Db.Insert(new Series { Title = "Weekly", CleanTitle = "weekly", SortTitle = "weekly", TitleSlug = "weekly", Path = "/series/weekly", ForeignSeriesId = Guid.NewGuid(), QualityProfileId = 1 });

            Work Add(int volumeNumber, bool inEdition) => Db.Insert(new Work { SeriesId = series.Id, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Magazine, Number = volumeNumber, VolumeNumber = volumeNumber, InEdition = inEdition, Title = "w", Monitored = true });

            var issue = Add(2025, true);
            var otherYear = Add(2026, true);
            var otherEdition = Add(2025, false);

            foreach (var work in new[] { issue, otherYear, otherEdition })
            {
                Db.Insert(new WorkHistory { SeriesId = series.Id, WorkId = work.Id, SourceTitle = "test", Date = DateTime.UtcNow, Quality = new QualityModel(Quality.ScanMQ), EventType = WorkHistoryEventType.Grabbed, Languages = new List<Language> { Language.English } });
            }

            Subject.GetByYear(series.Id, 2025, null).Select(h => h.WorkId).Should().Equal(issue.Id);
        }

        [Test]
        public void should_get_volume_history_by_volume_work_id()
        {
            var (series, volume, chapter, _, _) = GivenVolumeHistory(null);

            Subject.GetByVolume(series.Id, volume.Id, null).Select(h => h.WorkId).Should().BeEquivalentTo(new[] { volume.Id, chapter.Id });
        }

        [Test]
        public void should_include_partial_chapter_history_in_volume_history()
        {
            var (series, volume, chapter, _, _) = GivenVolumeHistory(null);
            var partial = Db.Insert(new Work { SeriesId = series.Id, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.PartialChapter, Number = 1.1m, VolumeNumber = 1, Title = "w", Monitored = true });
            Db.Insert(new WorkBinding { SeriesId = series.Id, ParentWorkId = chapter.Id, ChildWorkId = partial.Id });
            Db.Insert(new WorkHistory { SeriesId = series.Id, WorkId = partial.Id, SourceTitle = "test", Date = DateTime.UtcNow, Quality = new QualityModel(Quality.ScanMQ), EventType = WorkHistoryEventType.Grabbed, Languages = new List<Language> { Language.English } });

            Subject.GetByVolume(series.Id, volume.Id, null).Select(h => h.WorkId).Should().BeEquivalentTo(new[] { volume.Id, chapter.Id, partial.Id });
        }

        [Test]
        public void should_get_history_of_labeled_volume_by_work_id()
        {
            var (series, volume, chapter, _, _) = GivenVolumeHistory("Special");

            Subject.GetByVolume(series.Id, volume.Id, WorkHistoryEventType.Grabbed).Select(h => h.WorkId).Should().BeEquivalentTo(new[] { volume.Id, chapter.Id });
        }

        [Test]
        public void should_get_history_of_other_volume_with_same_number_by_its_work_id()
        {
            var (series, _, _, other, otherChapter) = GivenVolumeHistory(null);

            Subject.GetByVolume(series.Id, other.Id, null).Select(h => h.WorkId).Should().BeEquivalentTo(new[] { other.Id, otherChapter.Id });
        }

        private void GivenPagedHistory()
        {
            var series = Db.Insert(new Series { Title = "Paged", CleanTitle = "paged", SortTitle = "paged", TitleSlug = "paged", Path = "/series/paged", ForeignSeriesId = Guid.NewGuid(), QualityProfileId = 1 });
            var works = Enumerable.Range(1, 3)
                                  .Select(n => Db.Insert(new Work { SeriesId = series.Id, ForeignWorkId = Guid.NewGuid(), Number = n, Title = $"c{n}", Monitored = true }))
                                  .ToList();

            void Add(int seriesId, int workId, Quality quality, Language language) => Db.Insert(new WorkHistory
            {
                SeriesId = seriesId,
                WorkId = workId,
                SourceTitle = "test",
                Date = DateTime.UtcNow,
                Quality = new QualityModel(quality),
                EventType = WorkHistoryEventType.Grabbed,
                Languages = new List<Language> { language }
            });

            Add(series.Id, works[0].Id, Quality.ScanMQ, Language.English);
            Add(series.Id, works[1].Id, Quality.HybridHQ, Language.English);
            Add(series.Id, works[2].Id, Quality.ScanMQ, Language.French);
            Add(series.Id, 999, Quality.ScanMQ, Language.English);
            Add(999, works[0].Id, Quality.ScanMQ, Language.English);
        }

        [TestCase(null, null, "date", 3)]
        [TestCase(new[] { 2 }, null, "date", 1)]
        [TestCase(null, new[] { 32 }, "date", 2)]
        [TestCase(null, null, "quality", 3)]
        public void should_count_paged_history(int[] languages, int[] qualities, string sortKey, int expected)
        {
            GivenPagedHistory();

            var spec = new PagingSpec<WorkHistory> { Page = 1, PageSize = 1, SortKey = sortKey, SortDirection = SortDirection.Descending };

            var result = Subject.GetPaged(spec, languages, qualities);

            result.TotalRecords.Should().Be(expected);
            result.Records.Should().HaveCount(1);
        }
    }
}
