using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SubGroupParserFixture : CoreTest
    {
        [TestCase("[GHOST][1080p] Series - 25 [BD HEVC 10bit Dual Audio AC3][AE0ADDBA]", "GHOST")]
        [TestCase("Series Title - Chapter 021 [Standard Edition] - RlsGroup [English]", "RlsGroup")]
        public void should_parse_sub_group_from_title_as_release_group(string title, string expected)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(expected);
        }

        [TestCase("Series Title - Chapter 12 [German]")]
        [TestCase("Series Title - Chapter 12 [Japanese]")]
        [TestCase("Series Title - Chapter 12 [ German ]")]
        public void should_not_parse_language_name_as_release_group(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Should().NotBeNull();
            result.ReleaseGroup.Should().BeNull();
        }
    }
}
