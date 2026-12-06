using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Extras.Metadata.Consumers.ComicTags
{
    [TestFixture]
    public class ComicTagsMetadataFixture : CoreTest<ComicTagsMetadata>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title" };
        }

        private void GivenTarget(ComicTagsTarget target)
        {
            Subject.Definition = new MetadataDefinition { Settings = new ComicTagsMetadataSettings { Target = (int)target } };
        }

        private static WorkFile VolumeFile(int volume)
        {
            return new WorkFile { VolumeNumber = volume, Works = new List<Work> { new() { Kind = WorkKind.Volume, Number = volume, VolumeNumber = volume } } };
        }

        private static WorkFile ChapterFile(int volume, decimal number)
        {
            return new WorkFile { VolumeNumber = volume, Works = new List<Work> { new() { Kind = WorkKind.Chapter, Number = number, VolumeNumber = volume } } };
        }

        [Test]
        public void should_number_volume_files_for_komga()
        {
            GivenTarget(ComicTagsTarget.Komga);

            Subject.ChapterTags(_series, VolumeFile(3), new ComicTag { Volume = 3 }).Number.Should().Be("3");
        }

        [Test]
        public void should_keep_chapter_number_for_komga()
        {
            GivenTarget(ComicTagsTarget.Komga);

            Subject.ChapterTags(_series, ChapterFile(3, 12), new ComicTag { Volume = 3, Number = "12" }).Number.Should().Be("12");
        }

        [TestCase(ComicTagsTarget.Generic)]
        [TestCase(ComicTagsTarget.Kavita)]
        public void should_not_number_volume_files_for_other_targets(ComicTagsTarget target)
        {
            GivenTarget(target);

            Subject.ChapterTags(_series, VolumeFile(3), new ComicTag { Volume = 3 }).Number.Should().BeNull();
        }

        [Test]
        public void should_mark_specials_for_kavita()
        {
            GivenTarget(ComicTagsTarget.Kavita);

            Subject.ChapterTags(_series, VolumeFile(0), new ComicTag()).Format.Should().Be("Special");
        }

        [TestCase(ComicTagsTarget.Generic)]
        [TestCase(ComicTagsTarget.Komga)]
        public void should_not_mark_specials_for_other_targets(ComicTagsTarget target)
        {
            GivenTarget(target);

            Subject.ChapterTags(_series, VolumeFile(0), new ComicTag()).Format.Should().BeNull();
        }

        [Test]
        public void should_not_mark_regular_volumes_as_special_for_kavita()
        {
            GivenTarget(ComicTagsTarget.Kavita);

            Subject.ChapterTags(_series, VolumeFile(2), new ComicTag()).Format.Should().BeNull();
        }

        [TestCase(2.5, 2, "2.5")]
        [TestCase(0, 0, "0")]
        public void should_number_volume_files_by_work_number_for_komga(decimal number, int volume, string expected)
        {
            GivenTarget(ComicTagsTarget.Komga);
            var workFile = new WorkFile { VolumeNumber = volume, Works = new List<Work> { new() { Kind = WorkKind.Volume, Number = number, VolumeNumber = volume } } };

            Subject.ChapterTags(_series, workFile, new ComicTag { Volume = volume > 0 ? volume : null }).Number.Should().Be(expected);
        }

        [Test]
        public void should_number_volume_files_by_label_for_komga()
        {
            GivenTarget(ComicTagsTarget.Komga);
            var workFile = new WorkFile { VolumeNumber = 3, Works = new List<Work> { new() { Kind = WorkKind.Volume, Number = 3, NumberLabel = "3A", VolumeNumber = 3 } } };

            Subject.ChapterTags(_series, workFile, new ComicTag { Volume = 3 }).Number.Should().Be("3A");
        }
    }
}
