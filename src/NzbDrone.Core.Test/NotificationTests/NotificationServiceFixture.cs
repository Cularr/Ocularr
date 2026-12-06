using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationServiceFixture : CoreTest<NotificationService>
    {
        private GrabMessage _grabMessage;
        private ImportCompleteMessage _importCompleteMessage;

        [SetUp]
        public void Setup()
        {
            var notification = new Mock<INotification>();

            notification.SetupGet(s => s.Definition).Returns(new NotificationDefinition { Tags = new HashSet<int>(), OnImportComplete = true });
            notification.Setup(s => s.OnGrab(It.IsAny<GrabMessage>())).Callback<GrabMessage>(m => _grabMessage = m);

            notification.Setup(s => s.OnImportComplete(It.IsAny<ImportCompleteMessage>())).Callback<ImportCompleteMessage>(m => _importCompleteMessage = m);

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnGrabEnabled(It.IsAny<bool>()))
                  .Returns([notification.Object]);

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnImportCompleteEnabled(It.IsAny<bool>()))
                  .Returns([notification.Object]);
        }

        private static Work[] Volumes(params int?[] volumeNumbers)
        {
            return volumeNumbers.Select(v => new Work { Kind = WorkKind.Volume, VolumeNumber = v, Number = v, Title = $"Volume {v}" }).ToArray();
        }

        private string ImportComplete(params Work[] works)
        {
            var series = new Series { Title = "Series Title", Path = @"C:\Comics\Series Title".AsOsAgnostic(), Tags = new HashSet<int>() };
            var trackedDownload = new TrackedDownload
            {
                RemoteWork = new RemoteWork
                {
                    Series = series,
                    Works = new List<Work>(works),
                    ParsedWorkInfo = new ParsedWorkInfo { FullVolume = true, Quality = new QualityModel(Quality.Unknown) }
                },
                DownloadItem = new DownloadClientItem
                {
                    DownloadClientInfo = new DownloadClientItemClientInfo(),
                    OutputPath = new OsPath(@"C:\Downloads\Series Title".AsOsAgnostic())
                }
            };

            Subject.Handle(new DownloadCompletedEvent(trackedDownload, series, new List<Work>(works), [new WorkFile { RelativePath = "file.cbz" }], null));

            return _importCompleteMessage.Message;
        }

        private string Grab(params Work[] works)
        {
            var series = new Series { Title = "Series Title", Tags = new HashSet<int>() };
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
                .Should().Be("Series Title - Vol 1 Ch 5 + Ch 6 - Dog + Chainsaw [Unknown]");
        }

        [Test]
        public void should_show_volume_range_when_grabbing_multi_volume_pack()
        {
            Grab(Volumes(1, 2, 3)).Should().Be("Series Title - Volumes 1-3 [Unknown]");
        }

        [Test]
        public void should_show_volume_range_when_multi_volume_pack_is_imported()
        {
            ImportComplete(Volumes(1, 2, 3)).Should().Be("Series Title - Volumes 1-3 [Unknown]");
        }

        [Test]
        public void should_list_volumes_when_imported_volumes_are_not_contiguous()
        {
            ImportComplete(Volumes(1, 3)).Should().Be("Series Title - Volumes 1, 3 [Unknown]");
        }

        [Test]
        public void should_show_volume_when_volume_pack_is_imported()
        {
            ImportComplete(Volumes(2)).Should().Be("Series Title - Volume 2 [Unknown]");
        }

        [Test]
        public void should_name_imported_volume_without_number_by_series()
        {
            ImportComplete(new Work { Kind = WorkKind.Volume }).Should().Be("Series Title [Unknown]");
        }

        [Test]
        public void should_name_label_only_chapter()
        {
            Grab(new Work { Kind = WorkKind.Chapter, NumberLabel = "Alpha", Title = "Origins" })
                .Should().Be("Series Title - Ch Alpha - Origins [Unknown]");
        }

        [Test]
        public void should_name_work_without_number_by_series()
        {
            Grab(new Work { Kind = WorkKind.Volume, Title = "Chapter Title" })
                .Should().Be("Series Title - Chapter Title [Unknown]");
        }

        [Test]
        public void should_process_connection_queues_after_retag()
        {
            var notification = new Mock<INotification>();
            notification.SetupGet(s => s.Definition).Returns(new NotificationDefinition { Name = "LANraragi" });
            Mocker.GetMock<INotificationFactory>().Setup(s => s.GetAvailableProviders()).Returns([notification.Object]);

            Subject.HandleAsync(new RetagCompletedEvent());

            notification.Verify(v => v.ProcessQueue(), Times.Once());
        }
    }
}
