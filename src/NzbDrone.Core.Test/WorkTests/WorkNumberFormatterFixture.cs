using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkNumberFormatterFixture : CoreTest
    {
        [TestCase(1, 5, null, "Vol 1 Ch 5")]
        [TestCase(null, 5, null, "Ch 5")]
        [TestCase(0, 5, null, "Ch 5")]
        [TestCase(2, 10.5, null, "Vol 2 Ch 10.5")]
        [TestCase(null, null, "Alpha", "Ch Alpha")]
        [TestCase(3, null, "Extra", "Vol 3 Ch Extra")]
        public void should_format_chapter(int? volume, double? number, string label, string expected)
        {
            var work = new Work { Kind = WorkKind.Chapter, VolumeNumber = volume, Number = (decimal?)number, NumberLabel = label };

            WorkNumberFormatter.Format(work).Should().Be(expected);
        }

        [Test]
        public void should_format_volume()
        {
            var work = new Work { Kind = WorkKind.Volume, VolumeNumber = 3, Number = 3 };

            WorkNumberFormatter.Format(work).Should().Be("Vol 3");
        }

        [Test]
        public void should_format_label_only_volume()
        {
            var work = new Work { Kind = WorkKind.Volume, NumberLabel = "Special" };

            WorkNumberFormatter.Format(work).Should().Be("Vol Special");
        }

        [TestCase(WorkKind.Unknown, null, null, "Artbook", "Artbook")]
        [TestCase(WorkKind.Unknown, 2, 1, null, "1")]
        [TestCase(WorkKind.Unknown, null, 5, null, "5")]
        public void should_not_call_other_works_chapters(WorkKind kind, int? volume, int? number, string label, string expected)
        {
            var work = new Work { Kind = kind, VolumeNumber = volume, Number = number, NumberLabel = label };

            WorkNumberFormatter.Format(work).Should().Be(expected);
        }

        [Test]
        public void should_omit_volume_when_asked()
        {
            var work = new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 6 };

            WorkNumberFormatter.Format(work, false).Should().Be("Ch 6");
        }

        [Test]
        public void should_list_chapters_of_one_volume_once()
        {
            var works = new[]
            {
                new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 5 },
                new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 6 },
                new Work { Kind = WorkKind.Chapter, VolumeNumber = 2, Number = 7 }
            };

            WorkNumberFormatter.Format(works).Should().Be("Vol 1 Ch 5 + Ch 6 + Vol 2 Ch 7");
        }

        [Test]
        public void should_keep_volume_after_other_work()
        {
            var works = new[]
            {
                new Work { Kind = WorkKind.Unknown, VolumeNumber = 2, NumberLabel = "Artbook" },
                new Work { Kind = WorkKind.Chapter, VolumeNumber = 2, Number = 5 }
            };

            WorkNumberFormatter.Format(works).Should().Be("Artbook + Vol 2 Ch 5");
        }

        [Test]
        public void should_prefer_label_over_position()
        {
            var work = new Work { Kind = WorkKind.Chapter, Number = 24, NumberLabel = "23" };

            WorkNumberFormatter.Format(work).Should().Be("Ch 23");
        }

        [TestCase(null, null, "Series")]
        [TestCase(null, "Chapter Title", "Series - Chapter Title")]
        public void should_skip_missing_titles(string firstTitle, string secondTitle, string expected)
        {
            var works = new[] { new Work { Kind = WorkKind.Volume, Title = firstTitle }, new Work { Kind = WorkKind.Volume, Title = secondTitle } };

            WorkNumberFormatter.FormatTitle("Series", works).Should().Be(expected);
        }

        [TestCase(WorkKind.Volume)]
        [TestCase(WorkKind.Chapter)]
        [TestCase(WorkKind.Unknown)]
        public void should_not_label_work_without_number(WorkKind kind)
        {
            var work = new Work { Kind = kind };

            WorkNumberFormatter.Format(work).Should().BeEmpty();
        }
    }
}
