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
    public class HistoryRepositoryFixture : DbTest<HistoryRepository, ChapterHistory>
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
            var history = Builder<ChapterHistory>.CreateNew()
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
            var historyBluray = Builder<ChapterHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.HybridHQ))
                .With(c => c.SeriesId = 12)
                .With(c => c.EventType = ChapterHistoryEventType.Grabbed)
                .BuildNew();

            var historyDvd = Builder<ChapterHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.RetailLQ))
                .With(c => c.SeriesId = 12)
                .With(c => c.EventType = ChapterHistoryEventType.Grabbed)
             .BuildNew();

            Subject.Insert(historyBluray);
            Subject.Insert(historyDvd);

            var downloadHistory = Subject.FindDownloadHistory(12, new QualityModel(Quality.HybridHQ));

            downloadHistory.Should().HaveCount(1);
        }

        private ChapterHistory GivenHistory(int workId, string downloadId, ChapterHistoryEventType eventType)
        {
            var history = Builder<ChapterHistory>.CreateNew()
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
            var grab = GivenHistory(1, "DOWNLOAD", ChapterHistoryEventType.Grabbed);
            var retag = GivenHistory(1, null, ChapterHistoryEventType.WorkFileRetagged);

            retag.Date = grab.Date.AddHours(1);
            Subject.Update(retag);

            Subject.MostRecentForWork(1).Id.Should().Be(grab.Id);
        }

        [Test]
        public void should_find_every_imported_grab_for_work()
        {
            var olderGrab = GivenHistory(1, "IMPORTED", ChapterHistoryEventType.Grabbed);
            var import = GivenHistory(1, "IMPORTED", ChapterHistoryEventType.DownloadFolderImported);
            GivenHistory(1, "NOT_IMPORTED", ChapterHistoryEventType.Grabbed);

            var importedGrabs = Subject.FindImportedGrabs(1);

            importedGrabs.Should().ContainSingle();
            importedGrabs[0].Grabbed.Id.Should().Be(olderGrab.Id);
            importedGrabs[0].Imported.Id.Should().Be(import.Id);
        }

        [Test]
        public void should_pair_grab_with_newest_import_of_its_download()
        {
            GivenHistory(1, "DOWNLOAD", ChapterHistoryEventType.Grabbed);
            var olderImport = GivenHistory(1, "DOWNLOAD", ChapterHistoryEventType.DownloadFolderImported);
            var newerImport = GivenHistory(1, "DOWNLOAD", ChapterHistoryEventType.DownloadFolderImported);

            olderImport.Date = newerImport.Date.AddHours(-1);
            Subject.Update(olderImport);

            var importedGrabs = Subject.FindImportedGrabs(1);

            importedGrabs.Should().ContainSingle();
            importedGrabs[0].Imported.Id.Should().Be(newerImport.Id);
        }

        [Test]
        public void should_not_find_grab_imported_for_another_work()
        {
            GivenHistory(1, "DOWNLOAD", ChapterHistoryEventType.Grabbed);
            GivenHistory(2, "DOWNLOAD", ChapterHistoryEventType.DownloadFolderImported);

            Subject.FindImportedGrabs(1).Should().BeEmpty();
        }

        [Test]
        public void should_pair_grab_and_import_without_download_id()
        {
            GivenHistory(1, null, ChapterHistoryEventType.Grabbed);
            GivenHistory(1, null, ChapterHistoryEventType.DownloadFolderImported);

            Subject.FindImportedGrabs(1).Should().ContainSingle();
        }

        [Test]
        public void should_delete_history_items_by_seriesId()
        {
            var items = Builder<ChapterHistory>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.SeriesId = _series2.Id)
                .TheRest()
                .With(c => c.SeriesId = _series1.Id)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.HybridHQ))
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.EventType = ChapterHistoryEventType.Grabbed)
                .BuildListOfNew();

            Db.InsertMany(items);

            Subject.DeleteForSeries(new List<int> { _series1.Id });

            var dbItems = Subject.All();
            var removedItems = dbItems.Where(h => h.SeriesId == _series1.Id);
            var nonRemovedItems = dbItems.Where(h => h.SeriesId == _series2.Id);

            removedItems.Should().HaveCount(0);
            nonRemovedItems.Should().HaveCount(1);
        }

        private void GivenPagedHistory()
        {
            var series = Db.Insert(new Series { Title = "Paged", CleanTitle = "paged", SortTitle = "paged", TitleSlug = "paged", Path = "/series/paged", ForeignSeriesId = Guid.NewGuid(), QualityProfileId = 1 });
            var works = Enumerable.Range(1, 3)
                                  .Select(n => Db.Insert(new Work { SeriesId = series.Id, ForeignWorkId = Guid.NewGuid(), Number = n, Title = $"c{n}", Monitored = true }))
                                  .ToList();

            void Add(int seriesId, int workId, Quality quality, Language language) => Db.Insert(new ChapterHistory
            {
                SeriesId = seriesId,
                WorkId = workId,
                SourceTitle = "test",
                Date = DateTime.UtcNow,
                Quality = new QualityModel(quality),
                EventType = ChapterHistoryEventType.Grabbed,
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

            var spec = new PagingSpec<ChapterHistory> { Page = 1, PageSize = 1, SortKey = sortKey, SortDirection = SortDirection.Descending };

            var result = Subject.GetPaged(spec, languages, qualities);

            result.TotalRecords.Should().Be(expected);
            result.Records.Should().HaveCount(1);
        }
    }
}
