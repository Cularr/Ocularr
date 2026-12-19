using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class RefreshWorkCollectionFixture : DbTest<RefreshWorkService, Work>
    {
        private Series _series;
        private Guid _volume;
        private Guid _collection;
        private WorkCollectionRepository _collections;
        private bool _changeDuringRefresh;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IEditionProfileService>()
                  .Setup(s => s.GetOrDefault(It.IsAny<int>()))
                  .Returns(new EditionProfile { Items = new List<EditionProfileItem> { new(EditionProfileItemType.Ordering, "hierarchical") } });

            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.FindByIds(It.IsAny<List<int>>())).Returns(new List<Series>());
            Mocker.SetConstant<IWorkTitleService>(Mocker.Resolve<WorkTitleService>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());

            _series = Builder<Series>.CreateNew().With(s => s.Id = 1).With(s => s.SelectedCollectionId = null).Build();
            _volume = Guid.NewGuid();
            _collection = Guid.NewGuid();

            _collections = Mocker.Resolve<WorkCollectionRepository>();
            GivenRepository();
            Mocker.SetConstant<IEditionSelectionService>(Mocker.Resolve<EditionSelectionService>());
        }

        private SeriesInfo GivenInfo()
        {
            return new SeriesInfo
            {
                Series = _series,
                Works = new List<Work> { new() { ForeignWorkId = _volume, Kind = WorkKind.Volume, Number = 1, Title = "Volume 1" } },
                Bindings = new List<ForeignWorkBinding>(),
                Collections = new List<ForeignWorkCollection>
                {
                    new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = _collection, Kind = WorkKind.Volume, Language = "en" }, new List<Guid> { _volume })
                }
            };
        }

        private void GivenRepository()
        {
            var repository = new Mock<IWorkCollectionRepository>();

            repository.Setup(s => s.GetBySeriesId(_series.Id))
                      .Returns(() =>
                      {
                          var loaded = _collections.GetBySeriesId(_series.Id);

                          if (_changeDuringRefresh)
                          {
                              var changed = _collections.GetBySeriesId(_series.Id);

                              changed.ForEach(c => c.Monitored = false);
                              _collections.SetFields(changed, c => c.Monitored);
                              _changeDuringRefresh = false;
                          }

                          return loaded;
                      });
            repository.Setup(s => s.Insert(It.IsAny<WorkCollection>())).Returns<WorkCollection>(_collections.Insert);
            repository.Setup(s => s.Update(It.IsAny<WorkCollection>())).Returns<WorkCollection>(_collections.Update);
            repository.Setup(s => s.SetFields(It.IsAny<WorkCollection>(), It.IsAny<Expression<Func<WorkCollection, object>>[]>()))
                      .Callback<WorkCollection, Expression<Func<WorkCollection, object>>[]>((c, p) => _collections.SetFields(c, p));
            repository.Setup(s => s.DeleteMany(It.IsAny<List<WorkCollection>>())).Callback<List<WorkCollection>>(_collections.DeleteMany);

            Mocker.SetConstant(repository.Object);
        }

        [Test]
        public void should_keep_edition_toggle_changed_during_refresh()
        {
            Subject.RefreshWorks(_series, GivenInfo());
            _collections.GetBySeriesId(_series.Id).Single().Monitored.Should().BeTrue();

            _changeDuringRefresh = true;
            Subject.RefreshWorks(_series, GivenInfo());

            _collections.GetBySeriesId(_series.Id).Single().Monitored.Should().BeFalse();
        }
    }
}
