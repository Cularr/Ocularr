using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.ThingiProvider.Events;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class MediaServerVolumeFolderCheckFixture : CoreTest<MediaServerVolumeFolderCheck>
    {
        private List<INotification> _notifications;
        private List<Series> _series;

        [SetUp]
        public void Setup()
        {
            _notifications = new List<INotification>();
            _series = new List<Series>
            {
                new Series { Id = 1, Title = "Series Title", VolumeFolder = true },
                new Series { Id = 2, Title = "Other Series", VolumeFolder = true }
            };

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.GetAvailableProviders())
                  .Returns(_notifications);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(_series);

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                  .Returns("Some Warning Message");
        }

        private void GivenMediaServer(string name, params int[] seriesIds)
        {
            var notification = new Mock<IVolumeFolderSeriesNotification>();
            notification.SetupGet(s => s.Name).Returns(name);
            notification.Setup(s => s.GetVolumeFolderSeries(It.IsAny<IEnumerable<Series>>()))
                        .Returns<IEnumerable<Series>>(series => series.Where(s => seriesIds.Contains(s.Id)).ToList());
            _notifications.Add(notification.Object);
        }

        [Test]
        public void should_return_ok_without_media_server_connection()
        {
            _notifications.Add(Mock.Of<INotification>());

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_ok_when_no_series_is_split()
        {
            GivenMediaServer("Komga");

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_warning_for_split_series()
        {
            GivenMediaServer("Komga", 2);

            Subject.Check().ShouldBeWarning(wikiFragment: "media-server-volume-folders");

            Mocker.GetMock<ILocalizationService>()
                  .Verify(s => s.GetLocalizedString("MediaServerVolumeFolderHealthCheckMessage", It.Is<Dictionary<string, object>>(d => (string)d["series"] == "Other Series" && (string)d["serviceName"] == "Komga")), Times.Once());
        }

        [Test]
        public void should_name_each_media_server_and_series_once()
        {
            GivenMediaServer("Komga", 1, 2);
            GivenMediaServer("Stump", 1);

            Subject.Check().ShouldBeWarning();

            Mocker.GetMock<ILocalizationService>()
                  .Verify(s => s.GetLocalizedString("MediaServerVolumeFolderHealthCheckMessage", It.Is<Dictionary<string, object>>(d => (string)d["series"] == "Series Title, Other Series" && (string)d["serviceName"] == "Komga, Stump")), Times.Once());
        }

        [Test]
        public void should_return_ok_when_no_series_uses_volume_folders()
        {
            _series.ForEach(s => s.VolumeFolder = false);
            GivenMediaServer("Komga", 1);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_check_when_connection_is_added()
        {
            typeof(MediaServerVolumeFolderCheck).GetCustomAttributes(typeof(CheckOnAttribute), false).Cast<CheckOnAttribute>()
                .Should().Contain(a => a.EventType == typeof(ProviderAddedEvent<INotification>));
        }
    }
}
