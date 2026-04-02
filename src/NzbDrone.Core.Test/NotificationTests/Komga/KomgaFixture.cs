using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Komga;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.Komga
{
    [TestFixture]
    public class KomgaFixture : CoreTest<Notifications.Komga.Komga>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Title = "Test Series")
                                     .Build();

            Subject.Definition = new NotificationDefinition();
            Subject.Definition.Settings = new KomgaSettings
            {
                Host = "localhost",
                Port = 25600,
                ApiKey = "test-api-key",
                UpdateLibrary = true
            };
        }

        [Test]
        public void should_call_scan_on_download()
        {
            var message = Builder<DownloadMessage>.CreateNew()
                                                  .With(d => d.Series = _series)
                                                  .Build();

            Subject.OnDownload(message);
            Subject.ProcessQueue();

            Mocker.GetMock<IKomgaService>()
                  .Verify(v => v.Scan(It.IsAny<KomgaSettings>(), It.Is<Series>(s => s.Title == "Test Series")), Times.Once());
        }

        [Test]
        public void should_call_scan_on_rename()
        {
            Subject.OnRename(_series, null);
            Subject.ProcessQueue();

            Mocker.GetMock<IKomgaService>()
                  .Verify(v => v.Scan(It.IsAny<KomgaSettings>(), It.IsAny<Series>()), Times.Once());
        }

        [Test]
        public void should_call_scan_on_chapter_file_delete()
        {
            var message = Builder<ChapterDeleteMessage>.CreateNew()
                                                       .With(d => d.Series = _series)
                                                       .Build();

            Subject.OnChapterFileDelete(message);
            Subject.ProcessQueue();

            Mocker.GetMock<IKomgaService>()
                  .Verify(v => v.Scan(It.IsAny<KomgaSettings>(), It.IsAny<Series>()), Times.Once());
        }

        [Test]
        public void should_call_scan_on_series_add()
        {
            var message = Builder<SeriesAddMessage>.CreateNew()
                                                   .With(d => d.Series = _series)
                                                   .Build();

            Subject.OnSeriesAdd(message);
            Subject.ProcessQueue();

            Mocker.GetMock<IKomgaService>()
                  .Verify(v => v.Scan(It.IsAny<KomgaSettings>(), It.IsAny<Series>()), Times.Once());
        }

        [Test]
        public void should_not_call_scan_when_update_library_disabled()
        {
            Subject.Definition.Settings = new KomgaSettings
            {
                Host = "localhost",
                Port = 25600,
                ApiKey = "test-api-key",
                UpdateLibrary = false
            };

            var message = Builder<DownloadMessage>.CreateNew()
                                                  .With(d => d.Series = _series)
                                                  .Build();

            Subject.OnDownload(message);
            Subject.ProcessQueue();

            Mocker.GetMock<IKomgaService>()
                  .Verify(v => v.Scan(It.IsAny<KomgaSettings>(), It.IsAny<Series>()), Times.Never());
        }
    }
}
