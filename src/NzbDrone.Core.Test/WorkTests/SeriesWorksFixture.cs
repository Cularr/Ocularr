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

        [Test]
        public void should_take_volume_of_chapter_for_partial_chapter()
        {
            var seriesWorks = new SeriesWorks();
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 21 };
            var chapter = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 180 };
            var partial = new Work { Id = 3, Kind = WorkKind.PartialChapter, Number = 180.1m };

            seriesWorks.Works.AddRange(new[] { volume, chapter, partial });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = partial.Id });

            seriesWorks.GetVolumes(partial).Should().Equal(volume);
            seriesWorks.GetVolumeNumber(partial, null).Should().Be(21);
        }

        [Test]
        public void should_take_volume_itself_as_its_volume()
        {
            var seriesWorks = new SeriesWorks();
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };

            seriesWorks.Works.Add(volume);

            seriesWorks.GetVolumes(volume).Should().Equal(volume);
        }

        [Test]
        public void should_take_every_parent_volume_of_chapter()
        {
            var seriesWorks = new SeriesWorks();
            var single = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var omnibus = new Work { Id = 2, Kind = WorkKind.Volume, Number = 1 };
            var other = new Work { Id = 3, Kind = WorkKind.Unknown, Number = 1 };
            var chapter = new Work { Id = 4, Kind = WorkKind.Chapter, Number = 5 };

            seriesWorks.Works.AddRange(new[] { single, omnibus, other, chapter });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = single.Id, ChildWorkId = chapter.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = omnibus.Id, ChildWorkId = chapter.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = other.Id, ChildWorkId = chapter.Id });

            seriesWorks.GetVolumes(chapter).Should().BeEquivalentTo(new[] { single, omnibus });
        }

        [Test]
        public void should_take_own_number_of_volume_outside_selected_collection()
        {
            var seriesWorks = new SeriesWorks();
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 4 };

            seriesWorks.Works.Add(volume);
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 11, WorkId = volume.Id });

            seriesWorks.GetVolumeNumber(volume, 10).Should().Be(4);
        }

        [Test]
        public void should_take_edition_volume_of_chapter()
        {
            var seriesWorks = new SeriesWorks();
            var other = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1, InEdition = false };
            var edition = new Work { Id = 2, Kind = WorkKind.Volume, Number = 1 };
            var chapter = new Work { Id = 3, Kind = WorkKind.Chapter, Number = 5 };

            seriesWorks.Works.AddRange(new[] { other, edition, chapter });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = other.Id, ChildWorkId = chapter.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = edition.Id, ChildWorkId = chapter.Id });

            seriesWorks.GetEditionVolume(chapter).Should().Be(edition);
        }

        [Test]
        public void should_take_edition_chapters_of_volume()
        {
            var seriesWorks = new SeriesWorks();
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var chapter = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 1 };
            var outside = new Work { Id = 3, Kind = WorkKind.Chapter, Number = 2, InEdition = false };
            var extra = new Work { Id = 4, Kind = WorkKind.Unknown, Number = 3 };

            seriesWorks.Works.AddRange(new[] { volume, chapter, outside, extra });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = outside.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = extra.Id });

            seriesWorks.GetEditionChapters(volume).Should().Equal(chapter);
        }

        [Test]
        public void should_take_release_year_as_volume_number_of_magazine_work()
        {
            var seriesWorks = new SeriesWorks();
            var issue = new Work { Id = 1, Kind = WorkKind.Magazine, Number = 45, ReleaseDateUtc = new System.DateTime(2025, 11, 3, 0, 0, 0, System.DateTimeKind.Utc) };

            seriesWorks.Works.Add(issue);

            seriesWorks.GetVolumeNumber(issue, null).Should().Be(2025);
        }

        [Test]
        public void should_take_zero_as_volume_number_of_undated_magazine_work()
        {
            var seriesWorks = new SeriesWorks();
            var issue = new Work { Id = 1, Kind = WorkKind.Magazine, Number = 1 };

            seriesWorks.Works.Add(issue);

            seriesWorks.GetVolumeNumber(issue, null).Should().Be(0);
        }

        [Test]
        public void should_order_children_by_binding_position_with_gaps()
        {
            var seriesWorks = new SeriesWorks();
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var first = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 3 };
            var second = new Work { Id = 3, Kind = WorkKind.Chapter, Number = 1 };
            var third = new Work { Id = 4, Kind = WorkKind.Chapter, Number = 2 };

            seriesWorks.Works.AddRange(new[] { volume, first, second, third });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = third.Id, Position = 1 });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = first.Id, Position = 4 });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = second.Id, Position = 7 });

            seriesWorks.GetChildren(volume).Should().Equal(third, first, second);
        }

        [Test]
        public void should_order_children_without_position_by_number()
        {
            var seriesWorks = new SeriesWorks();
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var later = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 9 };
            var earlier = new Work { Id = 3, Kind = WorkKind.Chapter, Number = 8 };

            seriesWorks.Works.AddRange(new[] { volume, later, earlier });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = later.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = earlier.Id });

            seriesWorks.GetChildren(volume).Should().Equal(earlier, later);
        }
    }
}
