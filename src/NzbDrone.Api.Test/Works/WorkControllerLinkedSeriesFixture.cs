using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;
using NzbDrone.SignalR;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Works;
using Ocularr.Http;

namespace NzbDrone.Api.Test.Works
{
    [TestFixture]
    public class WorkControllerLinkedSeriesFixture : TestBase<WorkController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(2))
                  .Returns(new List<Work>
                  {
                      new() { Id = 809, SeriesId = 2 },
                      new() { Id = 76, SeriesId = 2 }
                  });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkLink>
                  {
                      new() { WorkId = 809, SeriesId = 1 },
                      new() { WorkId = 809, SeriesId = 2 },
                      new() { WorkId = 76, SeriesId = 2 }
                  });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => new List<NzbDrone.Core.Comic.Series>
                  {
                      new() { Id = 1, Title = "Series Title", TitleSlug = "series-title" },
                      new() { Id = 2, Title = "Weekly Series Title Magazine", TitleSlug = "weekly-series-title-magazine" }
                  }.Where(s => ids.Contains(s.Id)).ToList());
        }

        [Test]
        public void should_list_other_series_linking_a_work()
        {
            var works = Subject.GetWorks(2, null, new List<int>(), null, []).Result as Microsoft.AspNetCore.Http.HttpResults.Ok<List<WorkResource>>;

            var shared = works.Value.Single(w => w.Id == 809);
            shared.LinkedSeries.Should().ContainSingle();
            shared.LinkedSeries.Single().SeriesId.Should().Be(1);
            shared.LinkedSeries.Single().Title.Should().Be("Series Title");
            shared.LinkedSeries.Single().TitleSlug.Should().Be("series-title");

            works.Value.Single(w => w.Id == 76).LinkedSeries.Should().BeEmpty();
        }

        [Test]
        public void should_broadcast_linked_series_of_grabbed_work()
        {
            var messages = new List<SignalRMessage>();

            Mocker.GetMock<IBroadcastSignalRMessage>().SetupGet(s => s.IsConnected).Returns(true);
            Mocker.GetMock<IBroadcastSignalRMessage>()
                  .Setup(s => s.BroadcastMessage(It.IsAny<SignalRMessage>()))
                  .Callback<SignalRMessage>(m => messages.Add(m))
                  .Returns(Task.CompletedTask);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(2))
                  .Returns(new NzbDrone.Core.Comic.Series { Id = 2, Title = "Weekly Series Title Magazine" });

            Subject.Handle(new ChapterGrabbedEvent(new RemoteWork { Works = new List<Work> { new() { Id = 809, SeriesId = 2 } } }));

            var resource = ((ResourceChangeMessage<WorkResource>)messages.Single().Body).Resource;
            resource.Grabbed.Should().BeTrue();
            resource.LinkedSeries.Should().ContainSingle(s => s.SeriesId == 1);
        }
    }
}
