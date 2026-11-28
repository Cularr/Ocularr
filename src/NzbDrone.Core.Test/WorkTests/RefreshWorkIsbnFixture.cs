using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class RefreshWorkIsbnFixture : DbTest<RefreshWorkService, Work>
    {
        private Series _series;
        private Guid _volume;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(It.IsAny<int>(), It.IsAny<Language>()))
                  .Returns(new List<Language>());

            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.FindByIds(It.IsAny<List<int>>())).Returns(new List<Series>());
            Mocker.SetConstant<IWorkTitleService>(Mocker.Resolve<WorkTitleService>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());

            _series = Builder<Series>.CreateNew().With(s => s.Id = 1).With(s => s.SelectedCollectionId = null).Build();
            _volume = Guid.NewGuid();
        }

        private SeriesInfo GivenInfo(string isbn)
        {
            return new SeriesInfo
            {
                Series = _series,
                Works = new List<Work> { new() { ForeignWorkId = _volume, Kind = WorkKind.Volume, Number = 1, Title = "Volume 1", Isbn = isbn } },
                Bindings = new List<ForeignWorkBinding>(),
                Collections = new List<ForeignWorkCollection>()
            };
        }

        [Test]
        public void should_store_changed_isbn_and_report_tag_change()
        {
            Subject.RefreshWorks(_series, GivenInfo(null));

            var changed = Subject.RefreshWorks(_series, GivenInfo("9784088725093"));

            changed.Should().ContainSingle(w => w.ForeignWorkId == _volume);
            Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Single().Isbn.Should().Be("9784088725093");
        }
    }
}
