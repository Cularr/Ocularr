using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class CollectionControllerFixture : TestBase<CollectionController>
    {
        [TestCase(10, false)]
        [TestCase(20, true)]
        public void should_only_compare_profile_when_other_edition_is_toggled(int collectionId, bool compared)
        {
            var series = new NzbDrone.Core.Comic.Series { Id = 1, SelectedCollectionId = 10 };
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(series);

            Subject.SetCollectionsMonitored(new CollectionsMonitoredResource { SeriesId = 1, CollectionIds = new List<int> { collectionId }, Monitored = true });

            Mocker.GetMock<IApplyEditionProfileService>().Verify(v => v.SwitchToManualIfEditionsDiffer(series), compared ? Times.Once() : Times.Never());
        }
    }
}
