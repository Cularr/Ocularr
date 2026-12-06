using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MarkdownTextConverterFixture : CoreTest<MarkdownTextConverter>
    {
        [TestCase("**Tobble** is a *mercenary*.", "Tobble is a mercenary.")]
        [TestCase("__Tobble__ is a _mercenary_.", "Tobble is a mercenary.")]
        [TestCase("~~old~~ new", "old new")]
        [TestCase("Use `code` here", "Use code here")]
        [TestCase("Read [the wiki](https://example.com/wiki) first", "Read the wiki first")]
        [TestCase("Cover ![Cover](https://example.com/c.jpg) art", "Cover art")]
        [TestCase("See <https://example.com>", "See https://example.com")]
        [TestCase("snake_case_name stays", "snake_case_name stays")]
        [TestCase("5 * 3 * 2", "5 * 3 * 2")]
        [TestCase("Series &amp; Title", "Series & Title")]
        [TestCase("Line one<br>Line two", "Line one\nLine two")]
        [TestCase("A <b>bold</b> claim", "A bold claim")]
        [TestCase(@"Escaped \*stars\*", "Escaped *stars*")]
        public void should_convert_inline_markdown(string markdown, string expected)
        {
            Subject.ToPlainText(markdown).Should().Be(expected);
        }

        [Test]
        public void should_remove_block_markers()
        {
            var markdown = "## Story\n\n> Quoted text\n\n* First\n+ Second\n\n---\n\n(Source: MangaUpdates)";

            Subject.ToPlainText(markdown).Should().Be("Story\n\nQuoted text\n\n- First\n- Second\n\n(Source: MangaUpdates)");
        }

        [Test]
        public void should_collapse_blank_lines()
        {
            Subject.ToPlainText("One\r\n\r\n\r\n\r\nTwo  \n").Should().Be("One\n\nTwo");
        }

        [TestCase(null)]
        [TestCase("   ")]
        public void should_return_null_for_empty_text(string markdown)
        {
            Subject.ToPlainText(markdown).Should().BeNull();
        }
    }
}
