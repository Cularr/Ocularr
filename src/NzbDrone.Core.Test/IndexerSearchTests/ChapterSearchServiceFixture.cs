using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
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
    }
}
