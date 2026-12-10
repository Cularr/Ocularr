using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ComicTests.SeriesServiceTests
{
    [TestFixture]
    public class UpdateSeriesEditionFixture : CoreTest<SeriesService>
    {
        private Series _storedSeries;
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _storedSeries = Builder<Series>.CreateNew()
                .With(s => s.SelectedCollectionId = 1)
                .With(s => s.Ordering = Order.Hierarchical)
                .Build();

            _series = Builder<Series>.CreateNew()
                .With(s => s.SelectedCollectionId = 1)
                .With(s => s.Ordering = Order.Hierarchical)
                .Build();

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Series>()))
                .Returns(new AutoTaggingChanges());

            Mocker.SetConstant<IEditionSwitchService>(Mocker.Resolve<EditionSwitchService>());

            Mocker.GetMock<ISeriesRepository>()
                .Setup(s => s.Get(It.IsAny<int>()))
                .Returns(_storedSeries);

            Mocker.GetMock<ISeriesRepository>()
                .Setup(s => s.Update(It.IsAny<Series>()))
                .Returns<Series>(r => r);

            Mocker.GetMock<ISeriesRepository>()
                .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                .Returns(new List<Series> { _storedSeries });

            Mocker.GetMock<IManageCommandQueue>()
                .Setup(s => s.All())
                .Returns(new List<CommandModel>());
        }

        private WorkCollection GivenCollection(int id, WorkKind kind)
        {
            var collections = new List<WorkCollection>
            {
                new WorkCollection { Id = 1, SeriesId = _series.Id, Kind = WorkKind.Volume, Monitored = true },
                new WorkCollection { Id = id, SeriesId = _series.Id, Kind = kind }
            };

            Mocker.GetMock<IWorkCollectionRepository>()
                .Setup(s => s.GetBySeriesId(_series.Id))
                .Returns(collections);

            return collections[1];
        }

        [TestCase(WorkKind.Volume, Order.Hierarchical)]
        [TestCase(WorkKind.Chapter, Order.Sequential)]
        [TestCase(WorkKind.Magazine, Order.Chronological)]
        public void should_derive_ordering_from_selected_edition_kind(WorkKind kind, Order ordering)
        {
            _series.Ordering = ordering == Order.Hierarchical ? Order.Sequential : Order.Hierarchical;
            _series.SelectedCollectionId = 2;
            GivenCollection(2, kind);

            Subject.UpdateSeries(_series).Ordering.Should().Be(ordering);
        }

        [Test]
        public void should_evaluate_auto_tags_with_derived_ordering()
        {
            Order? taggedOrdering = null;

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Series>()))
                .Callback<Series>(s => taggedOrdering = s.Ordering)
                .Returns(new AutoTaggingChanges());

            _series.SelectedCollectionId = 2;
            GivenCollection(2, WorkKind.Chapter);

            Subject.UpdateSeries(_series);

            taggedOrdering.Should().Be(Order.Sequential);
        }

        [Test]
        public void should_evaluate_auto_tags_after_moving_toggle()
        {
            bool? taggedMonitored = null;

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Series>()))
                .Callback<Series>(s => taggedMonitored = s.SelectedCollection?.Value?.Monitored)
                .Returns(new AutoTaggingChanges());

            _series.SelectedCollectionId = 2;
            GivenCollection(2, WorkKind.Chapter);

            Subject.UpdateSeries(_series);

            taggedMonitored.Should().BeTrue();
        }

        [Test]
        public void should_keep_ordering_when_edition_is_unchanged()
        {
            _series.Ordering = Order.Sequential;
            GivenCollection(1, WorkKind.Volume);

            Subject.UpdateSeries(_series).Ordering.Should().Be(Order.Sequential);
        }

        [Test]
        public void should_switch_edition_against_stored_series_in_bulk_save()
        {
            _series.SelectedCollectionId = 2;
            var selected = GivenCollection(2, WorkKind.Chapter);

            Subject.UpdateSeries(new List<Series> { _series }, false);

            selected.Monitored.Should().BeTrue();
            Mocker.GetMock<ISeriesRepository>().Verify(v => v.UpdateMany(It.Is<List<Series>>(l => l[0].Ordering == Order.Sequential)), Times.Once());
        }

        [Test]
        public void should_not_switch_edition_when_bulk_save_is_refused()
        {
            _series.SelectedCollectionId = 2;
            var selected = GivenCollection(2, WorkKind.Chapter);

            Mocker.GetMock<ISeriesPathClashService>()
                .Setup(s => s.FindClash(It.IsAny<List<Series>>(), It.IsAny<Dictionary<int, string>>(), It.IsAny<HashSet<int>>()))
                .Returns(new ValidationFailure("Path", "Path is used by another series"));

            Assert.Throws<ValidationException>(() => Subject.UpdateSeries(new List<Series> { _series }, false));

            selected.Monitored.Should().BeFalse();
            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_evaluate_auto_tags_after_switching_edition_in_bulk_save()
        {
            bool? taggedMonitored = null;
            Order? taggedOrdering = null;

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Series>()))
                .Callback<Series>(s =>
                {
                    taggedMonitored = s.SelectedCollection?.Value?.Monitored;
                    taggedOrdering = s.Ordering;
                })
                .Returns(new AutoTaggingChanges());

            _series.SelectedCollectionId = 2;
            GivenCollection(2, WorkKind.Chapter);

            Subject.UpdateSeries(new List<Series> { _series }, false);

            taggedMonitored.Should().BeTrue();
            taggedOrdering.Should().Be(Order.Sequential);
        }
    }
}
