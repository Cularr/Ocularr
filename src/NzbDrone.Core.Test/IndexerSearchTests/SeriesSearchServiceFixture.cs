using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class SeriesSearchServiceFixture : CoreTest<SeriesSearchService>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = new Series
                      {
                          Id = 1,
                          Title = "Title",
                          Volumes = new List<Volume>(),
                          QualityProfile = new LazyLoaded<QualityProfile>(Builder<QualityProfile>.CreateNew().With(q => q.UpgradeAllowed = true).Build())
                      };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<int>()))
                  .Returns(_series);

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.VolumeSearch(_series.Id, It.IsAny<int>(), false, false, true, false))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));
        }

        [Test]
        public void should_only_include_monitored_volumes()
        {
            _series.Volumes = new List<Volume>
                              {
                                  new Volume { VolumeNumber = 0, Monitored = false },
                                  new Volume { VolumeNumber = 1, Monitored = true }
                              };

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(_series.Id, It.IsAny<int>(), false, true, true, false), Times.Exactly(_series.Volumes.Count(s => s.Monitored)));
        }

        [Test]
        public void should_only_search_missing_if_profile_does_not_allow_upgrades()
        {
            _series.Volumes = new List<Volume>
            {
                new Volume { VolumeNumber = 0, Monitored = false },
                new Volume { VolumeNumber = 1, Monitored = true }
            };

            _series.QualityProfile.Value.UpgradeAllowed = false;

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(_series.Id, It.IsAny<int>(), true, true, true, false), Times.Exactly(_series.Volumes.Count(s => s.Monitored)));
        }

        [Test]
        public void should_start_with_lower_volumes_first()
        {
            var volumeOrder = new List<int>();

            _series.Volumes = new List<Volume>
                              {
                                  new Volume { VolumeNumber = 3, Monitored = true },
                                  new Volume { VolumeNumber = 1, Monitored = true },
                                  new Volume { VolumeNumber = 2, Monitored = true }
                              };

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.VolumeSearch(_series.Id, It.IsAny<int>(), false, true, true, false))
                  .ReturnsAsync(new List<DownloadDecision>())
                  .Callback<int, int, bool, bool, bool, bool>((seriesId, volumeNumber, missingOnly, monitoredOnly, userInvokedSearch, interactiveSearch) => volumeOrder.Add(volumeNumber));

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            volumeOrder.First().Should().Be(_series.Volumes.OrderBy(s => s.VolumeNumber).First().VolumeNumber);
        }
    }
}
