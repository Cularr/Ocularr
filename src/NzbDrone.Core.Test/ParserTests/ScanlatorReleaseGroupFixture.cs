using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ScanlatorReleaseGroupFixture : CoreTest
    {
        [TestCase("Series Title - c019 (WebRip) [EN] [MangaDex] [Willow_Scans]", "Willow_Scans")]
        [TestCase("Series Title - c019 (WebRip) [EN] [MangaDex] [Hot_Pebble]", "Hot_Pebble")]
        [TestCase("Series Title - c019 (WebRip) [EN] [MangaDex] [`Quillmark]", "Quillmark")]
        public void should_parse_scanlator_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }

        [TestCase("Series Title - c019 (WebRip) [EN] [MangaDex] [Willow_Scans]", "Willow_Scans")]
        [TestCase("Series Title - c019 (WebRip) [EN] [MangaDex] [`Quillmark]", "Quillmark")]
        public void should_parse_scanlator_release_group_of_title(string title, string expected)
        {
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().Be(expected);
        }

        [TestCase("Series Title - c019 (WebRip) [EN] [MangaDex] [Digital_HQ]")]
        [TestCase("Series Title - c019 (WebRip) [EN] [MangaDex] [`]")]
        public void should_not_parse_tags_as_scanlator_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
        }
    }
}
