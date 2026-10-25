using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationServiceFixture : CoreTest<NotificationService>
    {
        private GrabMessage _grabMessage;

        [SetUp]
        public void Setup()
        {
            var notification = new Mock<INotification>();

            notification.SetupGet(s => s.Definition).Returns(new NotificationDefinition { Tags = new HashSet<int>() });
            notification.Setup(s => s.OnGrab(It.IsAny<GrabMessage>())).Callback<GrabMessage>(m => _grabMessage = m);

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnGrabEnabled(It.IsAny<bool>()))
                  .Returns(new List<INotification> { notification.Object });
        }

        private string Grab(params Work[] works)
        {
            var series = new Series { Title = "Chainsaw Man", Tags = new HashSet<int>() };
            var remoteWork = new RemoteWork
            {
                Series = series,
                Works = new List<Work>(works),
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.Unknown) }
            };

            Subject.Handle(new ChapterGrabbedEvent(remoteWork));

            return _grabMessage.Message;
        }

        [Test]
        public void should_name_volume_and_chapters()
        {
            Grab(new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 5, Title = "Dog" },
                 new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 6, Title = "Chainsaw" })
                .Should().Be("Chainsaw Man - Vol 1 Ch 5 + Ch 6 - Dog + Chainsaw [Unknown]");
        }

        [Test]
        public void should_name_label_only_chapter()
        {
            Grab(new Work { Kind = WorkKind.Chapter, NumberLabel = "Alpha", Title = "Origins" })
                .Should().Be("Chainsaw Man - Ch Alpha - Origins [Unknown]");
        }
    }
}
