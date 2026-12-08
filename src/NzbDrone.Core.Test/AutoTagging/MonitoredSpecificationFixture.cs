using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging.Specifications;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.AutoTagging
{
    [TestFixture]
    public class MonitoredSpecificationFixture : CoreTest<MonitoredSpecification>
    {
        [TestCase(true, true)]
        [TestCase(false, false)]
        public void should_match_selected_edition_toggle(bool monitored, bool expected)
        {
            var series = new Series { SelectedCollectionId = 1, SelectedCollection = new WorkCollection { Id = 1, Monitored = monitored } };

            Subject.IsSatisfiedBy(series).Should().Be(expected);
        }

        [TestCase(MonitorTypes.All)]
        [TestCase(MonitorTypes.None)]
        public void should_not_match_series_without_edition(MonitorTypes monitor)
        {
            var series = new Series { AddOptions = new AddSeriesOptions { Monitor = monitor } };

            Subject.IsSatisfiedBy(series).Should().BeFalse();
        }
    }
}
