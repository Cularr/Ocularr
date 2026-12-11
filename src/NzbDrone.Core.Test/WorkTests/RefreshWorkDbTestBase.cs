using System.Collections.Generic;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    public abstract class RefreshWorkDbTestBase : DbTest<RefreshWorkService, Work>
    {
        protected Series _series;

        [SetUp]
        public void SetupRefreshWork()
        {
            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(It.IsAny<int>(), It.IsAny<Language>()))
                  .Returns(new List<Language>());

            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.FindByIds(It.IsAny<List<int>>())).Returns(new List<Series>());
            Mocker.SetConstant<IWorkTitleService>(Mocker.Resolve<WorkTitleService>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());

            _series = Builder<Series>.CreateNew().With(s => s.Id = 1).With(s => s.SelectedCollectionId = null).Build();
        }
    }
}
