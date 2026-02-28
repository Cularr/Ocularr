using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class NormalizeChapterTitleFixture : CoreTest
    {
        [TestCase("Chapter Title", "chapter title")]
        [TestCase("A.B,C;", "a b c")]
        [TestCase("Chapter  Title", "chapter title")]
        [TestCase("French Title (1)", "french title")]
        [TestCase("Manga.Title.v01.Special.Chapter.Title.ScanHD-Ocularr", "chapter title")]
        [TestCase("Manga.Title.v01.Ch.000.Chapter.Title.720p-Ocularr", "chapter title")]
        public void should_normalize_chapter_title(string input, string expected)
        {
            var result = Parser.Parser.NormalizeChapterTitle(input);

            result.Should().Be(expected);
        }
    }
}
