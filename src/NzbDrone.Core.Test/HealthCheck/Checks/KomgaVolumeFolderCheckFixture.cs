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
    public class KomgaVolumeFolderCheckFixture : CoreTest<KomgaVolumeFolderCheck>
    {
        private List<NotificationDefinition> _notifications;
        private List<Series> _series;

        [SetUp]
        public void Setup()
        {
            _notifications = new List<NotificationDefinition>();
            _series = new List<Series>();

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.All())
                  .Returns(_notifications);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(_series);

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                  .Returns("Some Warning Message");
        }

        private NotificationDefinition GivenNotification(string implementation, params int[] tags)
        {
            var definition = new NotificationDefinition { Id = _notifications.Count + 1, Implementation = implementation, OnDownload = true, Tags = new HashSet<int>(tags) };
            _notifications.Add(definition);

            return definition;
        }

        private void GivenSeries(bool volumeFolder, params int[] tags)
        {
            _series.Add(new Series { Id = _series.Count + 1, Title = $"Series {_series.Count + 1}", VolumeFolder = volumeFolder, Tags = new HashSet<int>(tags) });
        }

        [Test]
        public void should_return_ok_without_komga_connection()
        {
            GivenNotification("Kavita");
            GivenSeries(true);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_ok_when_no_series_uses_volume_folders()
        {
            GivenNotification("Komga");
            GivenSeries(false);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_warning_when_series_uses_volume_folders()
        {
            GivenNotification("Komga");
            GivenSeries(false);
            GivenSeries(true);

            Subject.Check().ShouldBeWarning(wikiFragment: "komga-volume-folders");

            Mocker.GetMock<ILocalizationService>()
                  .Verify(s => s.GetLocalizedString("KomgaVolumeFolderHealthCheckMessage", It.Is<Dictionary<string, object>>(d => (string)d["series"] == "Series 2")), Times.Once());
        }

        [Test]
        public void should_return_ok_when_komga_connection_is_disabled()
        {
            GivenNotification("Komga").OnDownload = false;
            GivenSeries(true);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_ok_when_tags_do_not_match()
        {
            GivenNotification("Komga", 1);
            GivenSeries(true, 2);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_warning_when_tags_match()
        {
            GivenNotification("Komga", 1);
            GivenSeries(true, 1, 2);

            Subject.Check().ShouldBeWarning();
        }

        [Test]
        public void should_check_when_connection_is_added()
        {
            typeof(KomgaVolumeFolderCheck).GetCustomAttributes(typeof(CheckOnAttribute), false).Cast<CheckOnAttribute>()
                .Should().Contain(a => a.EventType == typeof(ProviderAddedEvent<INotification>));
        }
    }
}
