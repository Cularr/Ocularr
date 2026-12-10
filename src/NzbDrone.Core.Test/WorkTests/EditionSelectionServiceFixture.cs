using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class EditionSelectionServiceFixture : CoreTest<EditionSelectionService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                .With(s => s.Id = 1)
                .With(s => s.Ordering = Order.Sequential)
                .With(s => s.SelectedCollectionId = 1)
                .Build();

            _seriesWorks = new SeriesWorks
            {
                Works = Enumerable.Range(1, 4).Select(i => new Work { Id = i, SeriesId = 1 }).ToList(),
                Collections = new List<WorkCollection>
                {
                    new WorkCollection { Id = 1, Kind = WorkKind.Chapter, Language = "en" },
                    new WorkCollection { Id = 2, Kind = WorkKind.Volume, Language = "de" }
                },
                Members = new List<WorkCollectionMember>
                {
                    new WorkCollectionMember { CollectionId = 1, WorkId = 1 },
                    new WorkCollectionMember { CollectionId = 1, WorkId = 2 },
                    new WorkCollectionMember { CollectionId = 2, WorkId = 3 },
                    new WorkCollectionMember { CollectionId = 2, WorkId = 4 }
                }
            };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(It.IsAny<int>(), It.IsAny<Language>()))
                  .Returns(new List<Language>());

            Mocker.GetMock<IWorkCollectionRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(_seriesWorks.Collections);

            Mocker.GetMock<IWorkCollectionMemberRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(_seriesWorks.Members);
        }

        private void GivenFiles(params int[] workIds)
        {
            _seriesWorks.Works.Where(w => workIds.Contains(w.Id)).ToList().ForEach(w => w.FileState = WorkFileState.Direct);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksWithFiles(_series.Id))
                  .Returns(() => _seriesWorks.Works.Where(w => w.HasFile).ToList());
        }

        [Test]
        public void should_switch_to_edition_covering_files()
        {
            GivenFiles(3, 4);

            Subject.SelectFromFiles(_series);

            _series.SelectedCollectionId.Should().Be(2);
            Mocker.GetMock<ISeriesService>().Verify(s => s.UpdateSeries(_series, It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_not_credit_empty_collection_with_files()
        {
            _seriesWorks.Collections.Add(new WorkCollection { Id = 3, Kind = WorkKind.Chapter, Language = "en" });
            _series.SelectedCollectionId = 3;
            GivenFiles(3, 4);

            Subject.SelectFromFiles(_series);

            _series.SelectedCollectionId.Should().Be(2);
        }

        [Test]
        public void should_credit_edition_with_files_on_bound_children()
        {
            _seriesWorks.Works.Add(new Work { Id = 5, SeriesId = 1, Kind = WorkKind.Volume });
            _seriesWorks.Collections.Add(new WorkCollection { Id = 3, Kind = WorkKind.Volume, Language = "fr" });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 5 });
            _seriesWorks.Bindings.AddRange(new[] { 1, 2, 3 }.Select(c => new WorkBinding { ParentWorkId = 5, ChildWorkId = c }));
            GivenFiles(1, 2, 3);

            Subject.SelectFromFiles(_series);

            _series.SelectedCollectionId.Should().Be(3);
            Mocker.GetMock<ISeriesService>().Verify(s => s.UpdateSeries(_series, It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_not_credit_indirectly_covered_volume()
        {
            _seriesWorks.Works.Add(new Work { Id = 5, SeriesId = 1, Kind = WorkKind.Volume, FileState = WorkFileState.Indirect });
            _seriesWorks.Collections.Add(new WorkCollection { Id = 3, Kind = WorkKind.Volume, Language = "en" });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 5 });
            _seriesWorks.Bindings.AddRange(new[] { 1, 2 }.Select(c => new WorkBinding { ParentWorkId = 5, ChildWorkId = c }));
            GivenFiles(1, 2);

            Subject.SelectFromFiles(_series);

            _series.SelectedCollectionId.Should().Be(1);
        }

        [Test]
        public void should_keep_selection_without_files()
        {
            GivenFiles();

            Subject.SelectFromFiles(_series);

            _series.SelectedCollectionId.Should().Be(1);
            Mocker.GetMock<ISeriesService>().Verify(s => s.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_update_when_files_match_selected_edition()
        {
            GivenFiles(1, 2);

            Subject.SelectFromFiles(_series);

            _series.SelectedCollectionId.Should().Be(1);
            Mocker.GetMock<ISeriesService>().Verify(s => s.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_select_best_edition_of_ordering_kind()
        {
            _seriesWorks.Collections.Add(new WorkCollection { Id = 3, Kind = WorkKind.Volume, Language = "fr" });

            Subject.SelectForOrdering(_series, Order.Hierarchical).Id.Should().Be(2);
        }

        [Test]
        public void should_not_select_when_selected_edition_has_ordering_kind()
        {
            _seriesWorks.Collections.Add(new WorkCollection { Id = 3, Kind = WorkKind.Chapter, Language = "de" });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 3 });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 4 });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 1 });

            Subject.SelectForOrdering(_series, Order.Sequential).Should().BeNull();
        }

        [Test]
        public void should_not_select_without_edition_of_ordering_kind()
        {
            Subject.SelectForOrdering(_series, Order.Chronological).Should().BeNull();
        }

        [TestCase(MonitorTypes.All, true)]
        [TestCase(MonitorTypes.Future, true)]
        [TestCase(MonitorTypes.None, false)]
        public void should_start_default_edition_by_monitor_option_on_add(MonitorTypes monitor, bool monitored)
        {
            _series.AddOptions = new AddSeriesOptions { Monitor = monitor };

            var selected = Subject.SelectDefault(_series, _seriesWorks.Collections, _seriesWorks.Members, null);

            selected.Id.Should().Be(1);
            selected.Monitored.Should().Be(monitored);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_carry_toggle_of_removed_selected_edition(bool monitored)
        {
            _series.AddOptions = null;

            Subject.SelectDefault(_series, _seriesWorks.Collections, _seriesWorks.Members, monitored).Monitored.Should().Be(monitored);
        }

        [Test]
        public void should_keep_default_edition_on_when_it_was_already_monitored()
        {
            _series.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.None };
            _seriesWorks.Collections[0].Monitored = true;

            Subject.SelectDefault(_series, _seriesWorks.Collections, _seriesWorks.Members, false).Monitored.Should().BeTrue();
        }
    }
}
