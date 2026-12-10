using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class VolumeWorksEditionFixture : CoreTest<WorkService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<Work>
                  {
                      new Work { Id = 10, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 },
                      new Work { Id = 11, SeriesId = 1, Kind = WorkKind.Chapter, Number = 1, VolumeNumber = 1 },
                      new Work { Id = 20, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 },
                      new Work { Id = 30, SeriesId = 1, Kind = WorkKind.Volume, Number = 2 }
                  });

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { SeriesId = 1, ParentWorkId = 10, ChildWorkId = 11 },
                      new WorkBinding { SeriesId = 1, ParentWorkId = 20, ChildWorkId = 11 }
                  });

            Mocker.GetMock<IWorkCollectionRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<WorkCollection>
                  {
                      new WorkCollection { Id = 1, SeriesId = 1, Monitored = true },
                      new WorkCollection { Id = 2, SeriesId = 1, Monitored = false }
                  });

            Mocker.GetMock<IWorkCollectionMemberRepository>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<WorkCollectionMember>
                  {
                      new WorkCollectionMember { SeriesId = 1, CollectionId = 1, WorkId = 10 },
                      new WorkCollectionMember { SeriesId = 1, CollectionId = 1, WorkId = 30 },
                      new WorkCollectionMember { SeriesId = 1, CollectionId = 2, WorkId = 20 }
                  });
        }

        [TestCase(10, new[] { 10, 11, 20 })]
        [TestCase(20, new[] { 20, 11, 10 })]
        [TestCase(30, new[] { 30 })]
        public void should_include_volumes_of_other_editions_monitored_or_not(int volumeWorkId, int[] expected)
        {
            Subject.GetVolumeWorks(1, volumeWorkId).Select(w => w.Id).Should().BeEquivalentTo(expected);
        }
    }
}
