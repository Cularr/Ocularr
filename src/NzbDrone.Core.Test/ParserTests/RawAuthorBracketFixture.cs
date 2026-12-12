using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class RawAuthorBracketFixture : CoreTest
    {
        [TestCase("[ONE×山本タロウ] シリーズタイトル 第01巻")]
        [TestCase("[小林健太郎] シリーズタイトル 第21巻")]
        [TestCase("[山田花子] シリーズタイトル 第１２巻.cbz")]
        [TestCase("[山田花子] シリーズタイトル 第5話")]
        public void should_not_parse_author_bracket_of_japanese_raw_as_release_group(string title)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().BeNull();
            Parser.Parser.ParseTitle(title)?.ReleaseGroup.Should().BeNull();
        }

        [TestCase("[星月汉化组] 系列标题 第01卷", "星月汉化组")]
        [TestCase("[某漢化組] 標題 第01話", "某漢化組")]
        [TestCase("[Digital-Color] Title - 05 [ABCD1234]", "Digital-Color")]
        public void should_keep_leading_bracket_release_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().Be(expected);
        }
    }
}
