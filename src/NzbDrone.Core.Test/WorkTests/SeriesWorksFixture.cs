using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class SeriesWorksFixture : CoreTest
    {
        [Test]
        public void should_not_take_volume_number_from_other_edition_when_selected_volume_has_non_numeric_label()
        {
            var seriesWorks = new SeriesWorks();
            var selected = new Work { Id = 1, Kind = WorkKind.Volume, Number = 4, NumberLabel = "Special" };
            var other = new Work { Id = 2, Kind = WorkKind.Volume, Number = 2 };
            var chapter = new Work { Id = 3, Kind = WorkKind.Chapter, Number = 30 };

            seriesWorks.Works.AddRange(new[] { selected, other, chapter });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = selected.Id, ChildWorkId = chapter.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = other.Id, ChildWorkId = chapter.Id });
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 10, WorkId = selected.Id });
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 11, WorkId = other.Id });

            seriesWorks.GetVolumeNumber(chapter, 10).Should().BeNull();
        }

        [Test]
        public void should_take_label_number_of_selected_volume()
        {
            var seriesWorks = new SeriesWorks();
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 4, NumberLabel = "3" };
            var chapter = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 30 };

            seriesWorks.Works.AddRange(new[] { volume, chapter });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });

            seriesWorks.GetVolumeNumber(chapter, null).Should().Be(3);
        }
    }
}
