using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    public partial class WorkServiceFixture
    {
        private Work GivenHiddenVolumeWithSharedChapter()
        {
            var volume = new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume, InEdition = false };

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(volume.Id))
                  .Returns(volume);

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { volume.Id }))))
                  .Returns(new List<Work> { volume });

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<Work>
                  {
                      new Work { Id = 10, SeriesId = _series.Id, Kind = WorkKind.Volume, InEdition = false },
                      new Work { Id = 11, SeriesId = _series.Id, Kind = WorkKind.Chapter, InEdition = true },
                      new Work { Id = 12, SeriesId = _series.Id, Kind = WorkKind.Chapter, InEdition = false }
                  });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(_series.Id))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = 11 },
                      new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = 12 }
                  });

            return volume;
        }

        [Test]
        public void should_only_toggle_the_hidden_volume_itself()
        {
            var volume = GivenHiddenVolumeWithSharedChapter();

            Subject.SetWorkMonitored(volume.Id, false);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(_series.Id, It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 10 })), false), Times.Once());
        }

        [Test]
        public void should_cascade_only_from_selected_volumes_in_bulk()
        {
            var hidden = GivenHiddenVolumeWithSharedChapter();
            var selected = new Work { Id = 20, SeriesId = _series.Id, Kind = WorkKind.Volume };
            var works = Mocker.GetMock<IWorkRepository>().Object.GetBySeriesId(_series.Id);
            works.Add(new Work { Id = 20, SeriesId = _series.Id, Kind = WorkKind.Volume, InEdition = true });
            works.Add(new Work { Id = 21, SeriesId = _series.Id, Kind = WorkKind.Chapter, InEdition = true });
            Mocker.GetMock<IWorkRepository>().Setup(s => s.GetBySeriesId(_series.Id)).Returns(works);
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.Is<IEnumerable<int>>(ids => ids.Count() == 2)))
                  .Returns(new List<Work> { hidden, selected });
            var bindings = Mocker.GetMock<IWorkBindingRepository>().Object.GetBySeriesId(_series.Id);
            bindings.Add(new WorkBinding { ParentWorkId = 20, ChildWorkId = 21 });
            Mocker.GetMock<IWorkBindingRepository>().Setup(s => s.GetBySeriesId(_series.Id)).Returns(bindings);

            Subject.SetWorkMonitored(new[] { hidden.Id, selected.Id }, false);

            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(_series.Id, It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 10, 20, 21 })), false), Times.Once());
        }
    }
}
