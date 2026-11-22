using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class SetMonitoredFixture : CoreTest<WorkService>
    {
        [Test]
        public void should_publish_event_with_distinct_series_ids_when_setting_multiple_works()
        {
            var works = Builder<Work>.CreateListOfSize(3)
                .All().With(w => w.Kind = WorkKind.Unknown)
                .TheFirst(2).With(w => w.SeriesId = 1)
                .TheLast(1).With(w => w.SeriesId = 2)
                .Build()
                .ToList();

            var ids = works.Select(w => w.Id).ToList();

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(works);

            Subject.SetWorkMonitored(ids, false);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesWorksMonitoredChangedEvent>(e => e.SeriesIds.OrderBy(i => i).SequenceEqual(new[] { 1, 2 }))), Times.Once());
        }

        [Test]
        public void should_publish_event_with_series_id_when_setting_single_work()
        {
            var work = Builder<Work>.CreateNew()
                .With(w => w.Id = 10)
                .With(w => w.SeriesId = 5)
                .With(w => w.Kind = WorkKind.Unknown)
                .Build();

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(10))
                  .Returns(work);

            Subject.SetWorkMonitored(10, true);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesWorksMonitoredChangedEvent>(e => e.SeriesIds.SequenceEqual(new[] { 5 }))), Times.Once());
        }
    }
}
