using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class RefreshSeriesUnsortedFixture : CoreTest<RefreshSeriesService>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"))
                                     .With(s => s.Path = @"C:\comics\Series Title".AsOsAgnostic())
                                     .With(s => s.MainTitle = "Title1")
                                     .With(s => s.MainOverview = "Overview1")
                                     .Build();

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(_series.Id)).Returns(_series);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeries()).Returns(new List<Series> { _series });
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(It.IsAny<Guid>(), It.IsAny<Language>()))
                  .Returns(() => new SeriesInfo { Series = _series.JsonClone() });
            Mocker.GetMock<IAutoTaggingService>().Setup(s => s.GetTagChanges(It.IsAny<Series>())).Returns(new AutoTaggingChanges());
            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(_series.Path)).Returns(@"C:\comics".AsOsAgnostic());
        }

        private void GivenRescanAfterRefresh(RescanAfterRefreshType type)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RescanAfterRefresh).Returns(type);
        }

        [TestCase(RescanAfterRefreshType.Always, CommandTrigger.Scheduled, 1)]
        [TestCase(RescanAfterRefreshType.AfterManual, CommandTrigger.Manual, 1)]
        [TestCase(RescanAfterRefreshType.AfterManual, CommandTrigger.Scheduled, 0)]
        [TestCase(RescanAfterRefreshType.Never, CommandTrigger.Manual, 0)]
        public void should_read_unsorted_folders_after_refreshing_all_series(RescanAfterRefreshType type, CommandTrigger trigger, int times)
        {
            GivenRescanAfterRefresh(type);

            Subject.Execute(new RefreshSeriesCommand { Trigger = trigger });

            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ScanAll(), Times.Exactly(times));
        }

        [Test]
        public void should_read_unsorted_folder_of_new_series_root_folder()
        {
            GivenRescanAfterRefresh(RescanAfterRefreshType.Never);

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }, true));

            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ScanRootFolder(@"C:\comics".AsOsAgnostic()), Times.Once());
            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ScanAll(), Times.Never());
        }

        [Test]
        public void should_not_read_unsorted_folder_when_refreshing_existing_series()
        {
            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ScanRootFolder(It.IsAny<string>()), Times.Never());
        }
    }
}
