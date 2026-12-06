using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Stump;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Test.NotificationTests.Stump
{
    [TestFixture]
    public class StumpFixture : CoreTest<Notifications.Stump.Stump>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Title = "Series Title")
                                     .With(s => s.Tags = new HashSet<int>())
                                     .Build();

            Subject.Definition = new NotificationDefinition { Tags = new HashSet<int>() };
            Subject.Definition.Settings = new StumpSettings
            {
                Host = "localhost",
                ApiKey = "test-api-key",
                UpdateLibrary = true
            };

            Mocker.GetMock<IStumpService>()
                  .Setup(s => s.GetSeriesInSeriesBasedLibraries(It.IsAny<StumpSettings>(), It.IsAny<List<Series>>()))
                  .Returns<StumpSettings, List<Series>>((_, series) => series);
        }

        [Test]
        public void should_call_scan_on_download()
        {
            var message = Builder<DownloadMessage>.CreateNew()
                                                  .With(d => d.Series = _series)
                                                  .Build();

            Subject.OnDownload(message);
            Subject.ProcessQueue();

            Mocker.GetMock<IStumpService>()
                  .Verify(v => v.Scan(It.IsAny<StumpSettings>(), _series), Times.Once());
        }

        [Test]
        public void should_scan_all_libraries_when_enabled()
        {
            ((StumpSettings)Subject.Definition.Settings).ScanAllLibraries = true;

            Subject.OnRename(_series, null);
            Subject.ProcessQueue();

            Mocker.GetMock<IStumpService>().Verify(v => v.ScanAllLibraries(It.IsAny<StumpSettings>()), Times.Once());
            Mocker.GetMock<IStumpService>().Verify(v => v.Scan(It.IsAny<StumpSettings>(), It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_only_check_series_with_volume_folders_and_matching_tags()
        {
            Subject.Definition.Tags = new HashSet<int> { 1 };
            var volumeFolders = new Series { Id = 1, VolumeFolder = true, Tags = new HashSet<int> { 1 } };
            var otherTag = new Series { Id = 2, VolumeFolder = true, Tags = new HashSet<int> { 2 } };
            var plain = new Series { Id = 3, VolumeFolder = false, Tags = new HashSet<int> { 1 } };

            Subject.GetVolumeFolderSeries(new[] { volumeFolders, otherTag, plain }).Should().BeEquivalentTo(new[] { volumeFolders });
        }

        [Test]
        public void should_not_ask_stump_without_volume_folder_series()
        {
            Subject.GetVolumeFolderSeries(new[] { new Series { VolumeFolder = false, Tags = new HashSet<int>() } }).Should().BeEmpty();

            Mocker.GetMock<IStumpService>()
                  .Verify(v => v.GetSeriesInSeriesBasedLibraries(It.IsAny<StumpSettings>(), It.IsAny<List<Series>>()), Times.Never());
        }

        [Test]
        public void should_warn_in_test_when_series_based_library_holds_volume_folders()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<Series> { new Series { VolumeFolder = true, Tags = new HashSet<int>() } });

            var result = Subject.Test();

            result.IsValid.Should().BeTrue();
            result.Should().BeOfType<NzbDroneValidationResult>().Which.Warnings.Should().ContainSingle();

            Mocker.GetMock<ILocalizationService>()
                  .Verify(s => s.GetLocalizedString("NotificationsValidationVolumeFolders", It.Is<Dictionary<string, object>>(d => (int)d["count"] == 1 && (string)d["serviceName"] == "Stump")), Times.Once());
        }

        [Test]
        public void should_not_warn_in_test_when_test_fails()
        {
            Mocker.GetMock<IStumpService>()
                  .Setup(s => s.Test(It.IsAny<StumpSettings>()))
                  .Returns(new FluentValidation.Results.ValidationFailure("Host", "down"));

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<Series> { new Series { VolumeFolder = true, Tags = new HashSet<int>() } });

            var result = Subject.Test();

            result.IsValid.Should().BeFalse();
            result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be("Host");
        }
    }
}
