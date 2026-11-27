using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Komga;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation;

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

            Subject.OnWorkFileDelete(message);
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

        [Test]
        public void should_warn_in_test_when_series_use_volume_folders()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<Series> { new Series { VolumeFolder = true, Tags = new HashSet<int>() }, new Series { VolumeFolder = false, Tags = new HashSet<int>() } });

            var result = Subject.Test();

            result.IsValid.Should().BeTrue();
            result.Should().BeOfType<NzbDroneValidationResult>().Which.Warnings.Should().ContainSingle();

            Mocker.GetMock<ILocalizationService>()
                  .Verify(s => s.GetLocalizedString("NotificationsValidationVolumeFolders", It.Is<Dictionary<string, object>>(d => (int)d["count"] == 1 && (string)d["serviceName"] == "Komga")), Times.Once());
        }

        [Test]
        public void should_not_warn_in_test_without_volume_folders()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<Series> { new Series { VolumeFolder = false, Tags = new HashSet<int>() } });

            var result = Subject.Test();

            result.IsValid.Should().BeTrue();
            result.Should().BeOfType<NzbDroneValidationResult>().Which.Warnings.Should().BeEmpty();
        }

        [Test]
        public void should_report_volume_folder_series_with_matching_tags()
        {
            Subject.Definition.Tags = new HashSet<int> { 1 };
            var volumeFolders = new Series { Id = 1, VolumeFolder = true, Tags = new HashSet<int> { 1, 2 } };
            var otherTag = new Series { Id = 2, VolumeFolder = true, Tags = new HashSet<int> { 2 } };
            var plain = new Series { Id = 3, VolumeFolder = false, Tags = new HashSet<int> { 1 } };

            Subject.GetVolumeFolderSeries(new[] { volumeFolders, otherTag, plain }).Should().BeEquivalentTo(new[] { volumeFolders });
        }
    }
}
