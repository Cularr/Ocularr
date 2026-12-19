using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class SeriesControllerEditionFixture : TestBase<SeriesController>
    {
        [TestCase(10, 1, 0, 0)]
        [TestCase(10, 2, 1, 0)]
        [TestCase(20, 1, 0, 1)]
        [TestCase(20, 2, 0, 1)]
        public void should_apply_new_profile_unless_edition_was_picked_by_hand(int collectionId, int profileId, int applied, int compared)
        {
            var series = new NzbDrone.Core.Comic.Series { Id = 1, Title = "Title", Path = "/comics/Title", SelectedCollectionId = 10, EditionProfileId = 1, Language = Language.English, Tags = new HashSet<int>() };
            Mocker.GetMock<ISeriesService>().SetupSequence(s => s.GetSeries(1)).Returns(series).Returns((NzbDrone.Core.Comic.Series)null);

            var resource = series.ToResource();
            resource.SelectedCollectionId = collectionId;
            resource.EditionProfileId = profileId;

            Subject.Url = Mock.Of<IUrlHelper>();
            Subject.UpdateSeries(resource);

            Mocker.GetMock<IApplyEditionProfileService>().Verify(v => v.Apply(series), Times.Exactly(applied));
            Mocker.GetMock<IApplyEditionProfileService>().Verify(v => v.SwitchToManualIfEditionsDiffer(series), Times.Exactly(compared));
        }

        [Test]
        public void should_save_once_when_edition_outside_profile_was_picked()
        {
            var series = new NzbDrone.Core.Comic.Series { Id = 1, Title = "Title", Path = "/comics/Title", SelectedCollectionId = 10, EditionProfileId = 1, Language = Language.English, Tags = new HashSet<int>() };
            Mocker.GetMock<ISeriesService>().SetupSequence(s => s.GetSeries(1)).Returns(series).Returns((NzbDrone.Core.Comic.Series)null);
            Mocker.GetMock<IEditionSelectionService>().Setup(s => s.SelectByProfile(series)).Returns(new List<WorkCollection> { new WorkCollection { Id = 10 } });
            Mocker.GetMock<IWorkCollectionRepository>().Setup(s => s.GetBySeriesId(1)).Returns(new List<WorkCollection> { new WorkCollection { Id = 10 }, new WorkCollection { Id = 20 } });
            Mocker.SetConstant<IApplyEditionProfileService>(Mocker.Resolve<ApplyEditionProfileService>());

            var resource = series.ToResource();
            resource.SelectedCollectionId = 20;

            Subject.Url = Mock.Of<IUrlHelper>();
            Subject.UpdateSeries(resource);

            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.Is<NzbDrone.Core.Comic.Series>(s => s.EditionProfileId == 0), It.IsAny<string>(), It.IsAny<string>(), false), Times.Once());
            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.IsAny<NzbDrone.Core.Comic.Series>(), It.IsAny<bool>()), Times.Never());
        }
    }
}
