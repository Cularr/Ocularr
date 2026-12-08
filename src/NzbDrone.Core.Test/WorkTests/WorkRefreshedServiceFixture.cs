using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Comic;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkRefreshedServiceFixture : CoreTest<WorkRefreshedService>
    {
        [Test]
        public void should_search_recently_added_works_in_the_refreshed_series()
        {
            Mocker.SetConstant<ICacheManager>(new CacheManager());

            var magazine = new Series { Id = 2, Title = "Weekly Series Title Magazine" };
            var work = new Work { Id = 10, SeriesId = 2, Monitored = true, ReleaseDateUtc = DateTime.UtcNow.AddDays(-1) };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { work });

            Subject.Handle(new WorkInfoRefreshedEvent(magazine, new List<Work> { work }, new List<Work>(), new List<Work>()));
            Subject.Search(magazine);

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<ChapterSearchCommand>(c => c.SeriesId == 2 && c.WorkIds.Contains(10)), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        [Test]
        public void should_only_search_recently_added_works_of_monitored_editions()
        {
            Mocker.SetConstant<ICacheManager>(new CacheManager());

            var series = new Series { Id = 2, Title = "Series Title" };
            var hidden = new Work { Id = 10, SeriesId = 2, Monitored = true, InEdition = false, ReleaseDateUtc = DateTime.UtcNow.AddDays(-1) };
            var unmonitoredEdition = new Work { Id = 11, SeriesId = 2, Monitored = true, InMonitoredEdition = false, ReleaseDateUtc = DateTime.UtcNow.AddDays(-1) };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { hidden, unmonitoredEdition });

            Subject.Handle(new WorkInfoRefreshedEvent(series, new List<Work> { hidden, unmonitoredEdition }, new List<Work>(), new List<Work>()));
            Subject.Search(series);

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<ChapterSearchCommand>(c => c.WorkIds.Count == 1 && c.WorkIds.Contains(10)), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }
    }
}
