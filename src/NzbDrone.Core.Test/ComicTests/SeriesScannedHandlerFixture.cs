using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesScannedHandlerFixture : CoreTest<SeriesScannedHandler>
    {
        [Test]
        public void should_queue_search_before_publishing_series_add_completed()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.AddOptions = new AddSeriesOptions { SearchForMissingChapters = true })
                                        .Build();

            var calls = new List<string>();

            Mocker.GetMock<IManageCommandQueue>()
                  .Setup(s => s.Push(It.IsAny<MissingChapterSearchCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()))
                  .Callback(() => calls.Add("search"));

            Mocker.GetMock<IEventAggregator>()
                  .Setup(s => s.PublishEvent(It.IsAny<SeriesAddCompletedEvent>()))
                  .Callback(() => calls.Add("addCompleted"));

            Subject.Handle(new SeriesScannedEvent(series, new List<string>()));

            calls.Should().Equal("search", "addCompleted");
        }

        [Test]
        public void should_keep_add_options_until_series_has_an_edition()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.SelectedCollectionId = null)
                                        .With(s => s.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.None })
                                        .Build();

            Subject.Handle(new SeriesScannedEvent(series, new List<string>()));

            series.AddOptions.Should().NotBeNull();
            Mocker.GetMock<ISeriesService>().Verify(v => v.RemoveAddOptions(series), Times.Never());
            Mocker.GetMock<IWorkMonitoredService>().Verify(v => v.SetWorkMonitoredStatus(series, It.IsAny<MonitoringOptions>()), Times.Never());
        }

        [Test]
        public void should_select_edition_from_files_before_setting_monitored_works()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.AddOptions = new AddSeriesOptions())
                                        .Build();

            var calls = new List<string>();

            Mocker.GetMock<IEditionSelectionService>()
                  .Setup(s => s.SelectFromFiles(series))
                  .Callback(() => calls.Add("edition"));

            Mocker.GetMock<IWorkMonitoredService>()
                  .Setup(s => s.SetWorkMonitoredStatus(series, It.IsAny<MonitoringOptions>()))
                  .Callback(() => calls.Add("monitored"));

            Subject.Handle(new SeriesScannedEvent(series, new List<string>()));

            calls.Should().Equal("edition", "monitored");
        }

        [Test]
        public void should_not_select_edition_for_existing_series()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.AddOptions = null)
                                        .Build();

            Subject.Handle(new SeriesScannedEvent(series, new List<string>()));

            Mocker.GetMock<IEditionSelectionService>().Verify(s => s.SelectFromFiles(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_import_listed_unsorted_files_before_clearing_add_options()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.Path = "/comics/Series Title".AsOsAgnostic())
                                        .With(s => s.AddOptions = new AddSeriesOptions { UnsortedFiles = new List<string> { ".unsorted/Series Title 001.cbz".AsOsAgnostic(), "Other/Series Title 002.cbz".AsOsAgnostic() } })
                                        .Build();

            var calls = new List<string>();

            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(series.Path)).Returns("/comics".AsOsAgnostic());
            Mocker.GetMock<IUnsortedFolderScanner>()
                  .Setup(s => s.ImportFiles(series, "/comics".AsOsAgnostic(), series.AddOptions.UnsortedFiles))
                  .Callback(() => calls.Add("imported"));
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.RemoveAddOptions(series))
                  .Callback(() => calls.Add("cleared"));

            Subject.Handle(new SeriesScannedEvent(series, new List<string>()));

            calls.Should().Equal("imported", "cleared");
        }
    }
}
