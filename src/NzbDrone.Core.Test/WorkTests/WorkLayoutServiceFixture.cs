using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkLayoutServiceFixture : CoreTest<WorkLayoutService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private Work _volume;
        private Work _chapter;
        private Work _otherVolume;
        private Work _otherChapter;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1 };

            _volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            _chapter = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 1 };
            _otherVolume = new Work { Id = 3, Kind = WorkKind.Volume, Number = 1 };
            _otherChapter = new Work { Id = 4, Kind = WorkKind.Chapter, Number = 1 };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _volume, _chapter, _otherVolume, _otherChapter },
                Collections = new List<WorkCollection> { new WorkCollection { Id = 10 }, new WorkCollection { Id = 20 } },
                Members = new List<WorkCollectionMember>
                {
                    new WorkCollectionMember { CollectionId = 10, WorkId = _volume.Id, Position = 1 },
                    new WorkCollectionMember { CollectionId = 20, WorkId = _otherVolume.Id, Position = 1 }
                },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _volume.Id, ChildWorkId = _chapter.Id },
                    new WorkBinding { ParentWorkId = _otherVolume.Id, ChildWorkId = _otherChapter.Id }
                }
            };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);
        }

        private List<int> EditionIds()
        {
            return _seriesWorks.Works.Where(w => w.InEdition).Select(w => w.Id).ToList();
        }

        [Test]
        public void should_mark_selected_collection_and_bound_works_as_edition()
        {
            _series.SelectedCollectionId = 10;

            Subject.Recalculate(_series);

            EditionIds().Should().BeEquivalentTo(new[] { _volume.Id, _chapter.Id });
        }

        [Test]
        public void should_mark_all_works_as_edition_without_selected_collection()
        {
            _seriesWorks.Works.ForEach(w => w.InEdition = false);

            Subject.Recalculate(_series);

            EditionIds().Should().HaveCount(4);
        }

        [Test]
        public void should_move_edition_when_selected_collection_changes()
        {
            _series.SelectedCollectionId = 10;
            Subject.Recalculate(_series);

            var updated = new List<Work>();
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.UpdateLayout(It.IsAny<List<Work>>()))
                  .Callback<List<Work>>(updated.AddRange);

            _series.SelectedCollectionId = 20;
            Subject.Recalculate(_series);

            EditionIds().Should().BeEquivalentTo(new[] { _otherVolume.Id, _otherChapter.Id });
            updated.Select(w => w.Id).Should().BeEquivalentTo(_seriesWorks.Works.Select(w => w.Id));
        }

        private void GivenEditionSwitch(bool seriesMonitored)
        {
            _series.SelectedCollectionId = 10;
            Subject.Recalculate(_series);
            Mocker.GetMock<IWorkService>().Invocations.Clear();

            var oldSeries = new Series { Id = _series.Id, SelectedCollectionId = 10 };
            _series.SelectedCollectionId = 20;
            _series.Monitored = seriesMonitored;

            Subject.Handle(new SeriesEditedEvent(_series, oldSeries));
        }

        [Test]
        public void should_not_change_monitoring_when_recalculating()
        {
            _seriesWorks.Works.ForEach(w => w.Monitored = true);
            _series.SelectedCollectionId = 10;

            Subject.Recalculate(_series);

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_change_monitoring_when_collection_changes()
        {
            GivenEditionSwitch(true);

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.SetMonitored(It.IsAny<int>(), It.IsAny<IEnumerable<int>>(), It.IsAny<bool>()), Times.Never());
        }
    }
}
