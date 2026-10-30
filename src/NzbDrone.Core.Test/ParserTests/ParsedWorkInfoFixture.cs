using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ParsedWorkInfoFixture : CoreTest
    {
        [Test]
        public void should_be_possible_scene_volume_special_for_c00_in_a_regular_volume()
        {
            var parsedWorkInfo = new ParsedWorkInfo { VolumeNumbers = [2], ChapterNumbers = [0] };

            parsedWorkInfo.IsPossibleSceneVolumeSpecial.Should().BeTrue();
        }

        [Test]
        public void should_not_be_possible_scene_volume_special_in_volume_zero()
        {
            var parsedWorkInfo = new ParsedWorkInfo { VolumeNumbers = [0], ChapterNumbers = [0] };

            parsedWorkInfo.IsPossibleSceneVolumeSpecial.Should().BeFalse();
        }

        [Test]
        public void should_not_be_possible_scene_volume_special_without_a_volume()
        {
            var parsedWorkInfo = new ParsedWorkInfo { VolumeNumbers = [], ChapterNumbers = [0] };

            parsedWorkInfo.IsPossibleSceneVolumeSpecial.Should().BeFalse();
        }

        [Test]
        public void should_not_be_possible_special_chapter_without_a_volume_or_series_title()
        {
            var parsedWorkInfo = new ParsedWorkInfo { SeriesTitle = "", VolumeNumbers = [], ChapterNumbers = [7] };

            parsedWorkInfo.IsPossibleSpecialChapter.Should().BeFalse();
        }

        [Test]
        public void should_be_possible_special_chapter_in_volume_zero_without_series_title()
        {
            var parsedWorkInfo = new ParsedWorkInfo { SeriesTitle = "", VolumeNumbers = [0], ChapterNumbers = [7] };

            parsedWorkInfo.IsPossibleSpecialChapter.Should().BeTrue();
        }

        [TestCase(new[] { 1, 2, 3 }, "Volumes 01-03")]
        [TestCase(new[] { 1, 3, 5 }, "Volumes 01, 03, 05")]
        [TestCase(new[] { 2 }, "Volume 02")]
        [TestCase(new int[0], "[Unknown Volume]")]
        public void should_format_full_volume(int[] volumeNumbers, string expected)
        {
            var parsedWorkInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", VolumeNumbers = [.. volumeNumbers], FullVolume = true };

            parsedWorkInfo.ToString().Should().Contain(expected);
        }

        [Test]
        public void should_format_chapter_with_first_volume()
        {
            var parsedWorkInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", VolumeNumbers = [2], ChapterNumbers = [5, 6] };

            parsedWorkInfo.ToString().Should().Contain("V02C05-06");
        }

        [TestCase("Series Title v01-03 (Digital) (Group)", ReleaseType.MultiVolumePack)]
        [TestCase("Series Title v01 (Digital) (Group)", ReleaseType.VolumePack)]
        [TestCase("Series Title 001-002 (Digital) (Group)", ReleaseType.MultiChapter)]
        [TestCase("Series Title 001 (Digital) (Group)", ReleaseType.SingleChapter)]
        public void should_get_release_type(string title, ReleaseType expected)
        {
            Parser.Parser.ParseTitle(title).ReleaseType.Should().Be(expected);
        }
    }
}
