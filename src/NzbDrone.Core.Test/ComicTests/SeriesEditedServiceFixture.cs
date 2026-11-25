using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesEditedServiceFixture : CoreTest<SeriesEditedService>
    {
        private Series _old;
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _old = Builder<Series>.CreateNew()
                                  .With(s => s.Language = Language.English)
                                  .With(s => s.Ordering = Order.Hierarchical)
                                  .Build();
            _series = _old.JsonClone();
        }

        [Test]
        public void should_apply_language_locally()
        {
            _series.Language = Language.German;

            Subject.Handle(new SeriesEditedEvent(_series, _old));

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<ApplySeriesLanguageCommand>(c => c.SeriesIds.SequenceEqual(new[] { _series.Id })), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        [Test]
        public void should_not_queue_anything_when_ordering_changes()
        {
            _series.Ordering = Order.Sequential;

            Subject.Handle(new SeriesEditedEvent(_series, _old));

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<Command>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [Test]
        public void should_never_refresh_from_metadata_source()
        {
            _series.Language = Language.German;
            _series.Ordering = Order.Sequential;

            Subject.Handle(new SeriesEditedEvent(_series, _old));

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<RefreshSeriesCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }
    }
}
