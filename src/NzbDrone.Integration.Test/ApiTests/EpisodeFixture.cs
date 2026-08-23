using System.Linq;
using System.Threading;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Test.Common;
using Ocularr.Api.V3.Series;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class ChapterFixture : IntegrationTest
    {
        private SeriesResource _series;

        [SetUp]
        public void Setup()
        {
            _series = GivenSeriesWithChapters();
        }

        private SeriesResource GivenSeriesWithChapters()
        {
            var newSeries = Series.Lookup("archer").Single(c => c.BakaId == 110381);

            newSeries.QualityProfileId = 1;
            newSeries.Path = @"C:\Test\Archer".AsOsAgnostic();

            newSeries = Series.Post(newSeries);

            WaitForCompletion(() => Chapters.GetChaptersInSeries(newSeries.Id).Count > 0);

            return newSeries;
        }

        [Test]
        public void should_be_able_to_get_all_chapters_in_series()
        {
            Chapters.GetChaptersInSeries(_series.Id).Count.Should().BeGreaterThan(0);
        }

        [Test]
        public void should_be_able_to_get_a_single_chapter()
        {
            var chapters = Chapters.GetChaptersInSeries(_series.Id);

            Chapters.Get(chapters.First().Id).Should().NotBeNull();
        }

        [Test]
        public void should_be_able_to_set_monitor_status()
        {
            var chapters = Chapters.GetChaptersInSeries(_series.Id);
            var updatedChapter = chapters.First();
            updatedChapter.Monitored = false;

            Chapters.SetMonitored(updatedChapter).Monitored.Should().BeFalse();
        }

        [TearDown]
        public void TearDown()
        {
            Series.Delete(_series.Id);
            Thread.Sleep(2000);
        }
    }
}
