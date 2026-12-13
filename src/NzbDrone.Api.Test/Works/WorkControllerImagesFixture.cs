using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;
using NzbDrone.SignalR;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Works;
using Ocularr.Http;

namespace NzbDrone.Api.Test.Works
{
    [TestFixture]
    public class WorkControllerImagesFixture : TestBase<WorkController>
    {
        private Work _volume;

        [SetUp]
        public void Setup()
        {
            _volume = new Work { Id = 5, SeriesId = 2, Kind = WorkKind.Volume };
            _volume.Images.Add(new MediaCover(MediaCoverTypes.Poster, "https://images.example/volumes/1.jpg"));

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(2))
                  .Returns(new List<Work> { _volume });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkLink>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(2))
                  .Returns(new NzbDrone.Core.Comic.Series { Id = 2, Title = "Series Title" });
        }

        private List<WorkResource> GetWorksWithImages()
        {
            var result = Subject.GetWorks(2, null, new List<int>(), null, [WorkSubresource.Images]).Result as Microsoft.AspNetCore.Http.HttpResults.Ok<List<WorkResource>>;

            return result.Value;
        }

        [Test]
        public void should_return_local_cover_url()
        {
            Mocker.GetMock<IMapWorkCoversToLocal>()
                  .Setup(s => s.ConvertToLocalUrls(_volume, It.IsAny<SeriesWorks>()))
                  .Returns(new List<MediaCover> { new(MediaCoverTypes.Poster, "https://images.example/volumes/1.jpg") { Url = "/MediaCover/2/works/5/abc.jpg" } });

            GetWorksWithImages().Single().Images.Should().ContainSingle().Which.Url.Should().Be("/MediaCover/2/works/5/abc.jpg");
        }

        [Test]
        public void should_not_return_cover_that_is_not_cached()
        {
            Mocker.GetMock<IMapWorkCoversToLocal>()
                  .Setup(s => s.ConvertToLocalUrls(_volume, It.IsAny<SeriesWorks>()))
                  .Returns(new List<MediaCover>());

            GetWorksWithImages().Single().Images.Should().BeEmpty();
        }

        [Test]
        public void should_keep_local_cover_url_when_grabbed()
        {
            var messages = new List<SignalRMessage>();

            Mocker.GetMock<IBroadcastSignalRMessage>().SetupGet(s => s.IsConnected).Returns(true);
            Mocker.GetMock<IBroadcastSignalRMessage>()
                  .Setup(s => s.BroadcastMessage(It.IsAny<SignalRMessage>()))
                  .Callback<SignalRMessage>(m => messages.Add(m))
                  .Returns(Task.CompletedTask);

            Mocker.GetMock<IMapWorkCoversToLocal>()
                  .Setup(s => s.ConvertToLocalUrls(_volume, It.IsAny<SeriesWorks>()))
                  .Returns(new List<MediaCover> { new(MediaCoverTypes.Poster, "https://images.example/volumes/1.jpg") { Url = "/MediaCover/2/works/5/abc.jpg" } });

            Subject.Handle(new ChapterGrabbedEvent(new RemoteWork { Works = new List<Work> { _volume } }));

            ((ResourceChangeMessage<WorkResource>)messages.Single().Body).Resource.Images.Should().ContainSingle().Which.Url.Should().Be("/MediaCover/2/works/5/abc.jpg");
        }

        [Test]
        public void should_broadcast_downloaded_cover_to_every_linked_series()
        {
            var messages = new List<SignalRMessage>();
            var linked = new Work { Id = 5, SeriesId = 3, Kind = WorkKind.Volume, Images = _volume.Images };

            Mocker.GetMock<IBroadcastSignalRMessage>().SetupGet(s => s.IsConnected).Returns(true);
            Mocker.GetMock<IBroadcastSignalRMessage>()
                  .Setup(s => s.BroadcastMessage(It.IsAny<SignalRMessage>()))
                  .Callback<SignalRMessage>(m => messages.Add(m))
                  .Returns(Task.CompletedTask);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkLink> { new() { WorkId = 5, SeriesId = 2 }, new() { WorkId = 5, SeriesId = 3 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { _volume });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(3, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { linked });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { _volume });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(3))
                  .Returns(new NzbDrone.Core.Comic.Series { Id = 3, Title = "Weekly Series Title Magazine" });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<NzbDrone.Core.Comic.Series> { new() { Id = 2, Title = "Series Title" }, new() { Id = 3, Title = "Weekly Series Title Magazine" } });

            Mocker.GetMock<IMapWorkCoversToLocal>()
                  .Setup(s => s.ConvertToLocalUrls(It.IsAny<Work>(), It.IsAny<SeriesWorks>()))
                  .Returns(new List<MediaCover> { new(MediaCoverTypes.Poster, "https://images.example/volumes/1.jpg") { Url = "/MediaCover/works/5/abc.jpg" } });

            Subject.Handle(new WorkCoversUpdatedEvent(new NzbDrone.Core.Comic.Series { Id = 2 }, new List<Work> { _volume }));

            messages.Select(m => ((ResourceChangeMessage<WorkResource>)m.Body).Resource.SeriesId).Should().BeEquivalentTo(new[] { 2, 3 });
            messages.Select(m => ((ResourceChangeMessage<WorkResource>)m.Body).Resource.Images.Single().Url).Should().AllBe("/MediaCover/works/5/abc.jpg");
        }
    }
}
