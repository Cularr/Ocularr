using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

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
    }
}
