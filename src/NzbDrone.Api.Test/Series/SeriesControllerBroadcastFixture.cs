using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.Languages;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.SignalR;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;
using Ocularr.Http;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class SeriesControllerBroadcastFixture : TestBase<SeriesController>
    {
        private List<SignalRMessage> _messages;

        [SetUp]
        public void Setup()
        {
            _messages = new List<SignalRMessage>();

            Mocker.GetMock<IBroadcastSignalRMessage>().SetupGet(s => s.IsConnected).Returns(true);
            Mocker.GetMock<IBroadcastSignalRMessage>()
                  .Setup(s => s.BroadcastMessage(It.IsAny<SignalRMessage>()))
                  .Callback<SignalRMessage>(m => _messages.Add(m))
                  .Returns(Task.CompletedTask);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<int>()))
                  .Returns<int>(id => new NzbDrone.Core.Comic.Series { Id = id, Title = "Title", Path = "/comics/Title", QualityProfileId = 1, Language = Language.English, Tags = new HashSet<int>() });

            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksBySeries(It.IsAny<int>())).Returns(new List<Work>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksBySeries(It.IsAny<List<int>>())).Returns(new List<Work>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetCollections(It.IsAny<List<int>>())).Returns(new List<WorkCollection>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetCollectionMembers(It.IsAny<List<int>>())).Returns(new List<WorkCollectionMember>());
            Mocker.GetMock<IAlternativeTitleService>().Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>())).Returns(new List<AlternativeTitle>());
            Mocker.GetMock<ISeriesTranslationService>().Setup(s => s.GetTranslations(It.IsAny<int>())).Returns(new List<SeriesTranslation>());
            Mocker.GetMock<ISeriesStatisticsService>()
                  .Setup(s => s.SeriesStatistics(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns<int, int>((id, _) => new SeriesStatistics { SeriesId = id, VolumeStatistics = new List<VolumeStatistics>() });
        }

        [Test]
        public void should_broadcast_series_with_changed_file_states()
        {
            Subject.Handle(new WorkFileStatesChangedEvent(new List<int> { 1, 2 }, new List<Work>()));

            _messages.Select(m => ((ResourceChangeMessage<SeriesResource>)m.Body).Resource.Id).Should().BeEquivalentTo(new[] { 1, 2 });
            _messages.Should().OnlyContain(m => ((ResourceChangeMessage<SeriesResource>)m.Body).Action == ModelAction.Updated);
        }
    }
}
