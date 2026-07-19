using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Kavita;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.Kavita
{
    [TestFixture]
    public class KavitaFixture : CoreTest<Notifications.Kavita.Kavita>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().Build();

            Subject.Definition = new NotificationDefinition
            {
                Settings = new KavitaSettings
                {
                    Host = "localhost",
                    ApiKey = "test-api-key"
                }
            };
        }

        [Test]
        public void should_support_library_events()
        {
            Subject.SupportsOnDownload.Should().BeTrue();
            Subject.SupportsOnImportComplete.Should().BeTrue();
            Subject.SupportsOnRename.Should().BeTrue();
            Subject.SupportsOnSeriesAdd.Should().BeTrue();
            Subject.SupportsOnSeriesDelete.Should().BeTrue();
            Subject.SupportsOnWorkFileDelete.Should().BeTrue();
            Subject.SupportsOnGrab.Should().BeFalse();
            Subject.SupportsOnHealthIssue.Should().BeFalse();
        }

        [Test]
        public void should_scan_series_once_per_queue()
        {
            var message = Builder<SeriesAddMessage>.CreateNew().With(m => m.Series = _series).Build();

            Subject.OnSeriesAdd(message);
            Subject.OnSeriesAdd(message);
            Subject.ProcessQueue();

            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.Scan(It.IsAny<KavitaSettings>(), _series), Times.Once());
        }

        [Test]
        public void should_keep_queues_of_servers_on_same_host_apart()
        {
            var other = new Notifications.Kavita.Kavita(Mocker.GetMock<IKavitaService>().Object, Mocker.Resolve<ICacheManager>(), TestLogger);
            other.Definition = new NotificationDefinition
            {
                Settings = new KavitaSettings
                {
                    Host = "localhost",
                    Port = 5001,
                    ApiKey = "other-api-key"
                }
            };

            var message = Builder<SeriesAddMessage>.CreateNew().With(m => m.Series = _series).Build();

            Subject.OnSeriesAdd(message);
            other.OnSeriesAdd(message);
            Subject.ProcessQueue();
            other.ProcessQueue();

            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.Scan(It.Is<KavitaSettings>(s => s.Port == 5000), _series), Times.Once());
            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.Scan(It.Is<KavitaSettings>(s => s.Port == 5001), _series), Times.Once());
        }

        [Test]
        public void should_keep_queues_of_connections_with_same_url_apart()
        {
            Subject.Definition.Id = 1;

            var other = new Notifications.Kavita.Kavita(Mocker.GetMock<IKavitaService>().Object, Mocker.Resolve<ICacheManager>(), TestLogger);
            other.Definition = new NotificationDefinition
            {
                Id = 2,
                Settings = new KavitaSettings
                {
                    Host = "localhost",
                    ApiKey = "other-api-key"
                }
            };

            var message = Builder<SeriesAddMessage>.CreateNew().With(m => m.Series = _series).Build();

            Subject.OnSeriesAdd(message);
            other.OnSeriesAdd(message);
            Subject.ProcessQueue();
            other.ProcessQueue();

            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.Scan(It.Is<KavitaSettings>(s => s.ApiKey == "test-api-key"), _series), Times.Once());
            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.Scan(It.Is<KavitaSettings>(s => s.ApiKey == "other-api-key"), _series), Times.Once());
        }

        [Test]
        public void should_scan_all_libraries_when_enabled()
        {
            ((KavitaSettings)Subject.Definition.Settings).ScanAllLibraries = true;

            Subject.OnSeriesAdd(Builder<SeriesAddMessage>.CreateNew().With(m => m.Series = _series).Build());
            Subject.ProcessQueue();

            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.ScanAllLibraries(It.IsAny<KavitaSettings>()), Times.Once());
            Mocker.GetMock<IKavitaService>()
                  .Verify(v => v.Scan(It.IsAny<KavitaSettings>(), It.IsAny<Series>()), Times.Never());
        }
    }
}
