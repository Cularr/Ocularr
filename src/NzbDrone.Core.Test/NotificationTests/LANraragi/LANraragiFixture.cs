using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.LANraragi;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Test.NotificationTests.LANraragi
{
    [TestFixture]
    public class LANraragiFixture : CoreTest<Notifications.LANraragi.LANraragi>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Title = "Sousou no Frieren")
                                     .With(s => s.Tags = new HashSet<int>())
                                     .Build();

            Subject.Definition = new NotificationDefinition { Tags = new HashSet<int>() };
            Subject.Definition.Settings = new LANraragiSettings
            {
                Host = "localhost",
                ApiKey = "test-api-key",
                UpdateLibrary = true
            };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeries()).Returns(new List<Series> { _series });
            Mocker.GetMock<ILANraragiService>()
                  .Setup(s => s.GetComicFolderSeries(It.IsAny<List<Series>>()))
                  .Returns(new List<Series>());
        }

        [Test]
        public void should_sync_series_on_download()
        {
            Subject.OnDownload(Builder<DownloadMessage>.CreateNew().With(d => d.Series = _series).Build());
            Subject.ProcessQueue();

            Mocker.GetMock<ILANraragiService>().Verify(v => v.Sync(It.IsAny<LANraragiSettings>(), _series), Times.Once());
        }

        [Test]
        public void should_rescan_when_scanning_all_libraries()
        {
            ((LANraragiSettings)Subject.Definition.Settings).ScanAllLibraries = true;

            Subject.OnRename(_series, null);
            Subject.ProcessQueue();

            Mocker.GetMock<ILANraragiService>().Verify(v => v.ScanAllLibraries(It.IsAny<LANraragiSettings>()), Times.Once());
            Mocker.GetMock<ILANraragiService>().Verify(v => v.Sync(It.IsAny<LANraragiSettings>(), It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_warn_about_comic_folders_in_tagged_series()
        {
            Mocker.GetMock<ILANraragiService>()
                  .Setup(s => s.GetComicFolderSeries(It.Is<List<Series>>(l => l.Contains(_series))))
                  .Returns(new List<Series> { _series });

            var result = (NzbDroneValidationResult)Subject.Test();

            result.IsValid.Should().BeTrue();
            result.Warnings.Should().ContainSingle();
        }

        [Test]
        public void should_only_check_series_with_matching_tags()
        {
            Subject.Definition.Tags = new HashSet<int> { 1 };

            Subject.Test();

            Mocker.GetMock<ILANraragiService>().Verify(v => v.GetComicFolderSeries(It.Is<List<Series>>(l => l.Count == 0)), Times.Once());
        }

        [Test]
        public void should_not_check_comic_folders_when_connection_fails()
        {
            Mocker.GetMock<ILANraragiService>()
                  .Setup(s => s.Test(It.IsAny<LANraragiSettings>()))
                  .Returns(new FluentValidation.Results.ValidationFailure("Host", "Unable to connect"));

            Subject.Test().Errors.Should().ContainSingle();
            Mocker.GetMock<ILANraragiService>().Verify(v => v.GetComicFolderSeries(It.IsAny<List<Series>>()), Times.Never());
        }

        [Test]
        public void should_sync_unfinished_series_again_on_next_cycle()
        {
            Mocker.GetMock<ILANraragiService>()
                  .SetupSequence(s => s.Sync(It.IsAny<LANraragiSettings>(), _series))
                  .Returns(true)
                  .Returns(false);

            Subject.OnDownload(Builder<DownloadMessage>.CreateNew().With(d => d.Series = _series).Build());
            Subject.ProcessQueue();
            Mocker.GetMock<ILANraragiService>().Verify(v => v.Sync(It.IsAny<LANraragiSettings>(), _series), Times.Once());

            Subject.ProcessQueue();
            Subject.ProcessQueue();
            Mocker.GetMock<ILANraragiService>().Verify(v => v.Sync(It.IsAny<LANraragiSettings>(), _series), Times.Exactly(2));
        }
    }
}
