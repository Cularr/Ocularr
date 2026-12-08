using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.SeriesStatsTests
{
    [TestFixture]
    public class SeriesStatisticsServiceFixture : CoreTest<SeriesStatisticsService>
    {
        private List<VolumeStatistics> _seriesRows;
        private List<VolumeStatistics> _volumeRows;

        [SetUp]
        public void Setup()
        {
            _seriesRows = new List<VolumeStatistics>
            {
                new() { SeriesId = 1, VolumeNumber = 1, TotalChapterCount = 3, WorkFileCount = 1 },
                new() { SeriesId = 1, VolumeNumber = 0, TotalChapterCount = 2, WorkFileCount = 0 }
            };

            _volumeRows = new List<VolumeStatistics>
            {
                new() { SeriesId = 1, WorkId = 10, TotalChapterCount = 3 },
                new() { SeriesId = 1, WorkId = 20, TotalChapterCount = 2 }
            };

            Mocker.GetMock<ISeriesStatisticsRepository>().Setup(s => s.SeriesStatistics(1)).Returns(_seriesRows);
            Mocker.GetMock<ISeriesStatisticsRepository>().Setup(s => s.SeriesStatistics()).Returns(_seriesRows);
            Mocker.GetMock<ISeriesStatisticsRepository>().Setup(s => s.VolumeStatistics(1)).Returns(_volumeRows);
            Mocker.GetMock<ISeriesStatisticsRepository>().Setup(s => s.HiddenEditionsMonitored(It.IsAny<int?>())).Returns(new Dictionary<int, int> { { 1, 2 } });
            Mocker.GetMock<ISeriesStatisticsRepository>().Setup(s => s.VolumeStatistics()).Returns(_volumeRows);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeriesQualityProfiles()).Returns(new Dictionary<int, int>());
            Mocker.GetMock<IQualityProfileService>().Setup(s => s.All()).Returns(new List<QualityProfile>());
        }

        [Test]
        public void should_attach_volume_statistics_by_work_id_and_keep_series_totals()
        {
            var stats = Subject.SeriesStatistics(1, 1);

            stats.TotalChapterCount.Should().Be(5);
            stats.WorkFileCount.Should().Be(1);
            stats.HiddenEditionsMonitored.Should().Be(2);
            stats.VolumeStatistics.Select(v => v.WorkId).Should().Equal(10, 20);
        }

        [Test]
        public void should_attach_volume_statistics_by_work_id_for_all_series()
        {
            var stats = Subject.SeriesStatistics().Single();

            stats.TotalChapterCount.Should().Be(5);
            stats.HiddenEditionsMonitored.Should().Be(2);
            stats.VolumeStatistics.Select(v => v.WorkId).Should().Equal(10, 20);
        }
    }
}
