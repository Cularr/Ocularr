using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class NamedChapterPartFixture : PartialChapterParsingTestBase
    {
        private Work _chapter;

        [SetUp]
        public void Setup()
        {
            _chapter = GivenWork(180m);
        }

        private Work GivenPartialChapter(decimal number)
        {
            return GivenPartialChapter(_chapter, number);
        }

        [Test]
        public void should_map_named_part_without_total_to_partial_chapter()
        {
            GivenPartialChapter(180.1m);
            var second = GivenPartialChapter(180.2m);
            var info = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2");

            var works = GetWorks(info);

            works.Should().Equal(second);
            info.IsChapterPart.Should().BeTrue();
            info.ChapterPart.Should().Be(2);
            info.IsTakenByWork(works).Should().BeTrue();
        }

        [Test]
        public void should_map_named_part_with_matching_total_to_partial_chapter()
        {
            GivenPartialChapter(180.1m);
            var second = GivenPartialChapter(180.2m);

            GetWorks(Parser.Parser.ParseTitle("Series Title c180 (Part 2 of 2)")).Should().Equal(second);
        }

        [Test]
        public void should_keep_named_part_on_chapter_when_total_differs()
        {
            GivenPartialChapter(180.1m);
            GivenPartialChapter(180.2m);
            var info = Parser.Parser.ParseTitle("Series Title c180 (Part 2 of 3)");

            var works = GetWorks(info);

            works.Should().Equal(_chapter);
            info.IsTakenByWork(works).Should().BeFalse();
        }

        [Test]
        public void should_keep_named_part_on_chapter_next_to_extra()
        {
            GivenWork(180.2m, WorkCountType.Extra);

            GetWorks(Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2")).Should().Equal(_chapter);
        }

        [Test]
        public void should_map_mixed_named_parts_to_partial_chapters()
        {
            var first = GivenPartialChapter(180.1m);
            var second = GivenPartialChapter(180.2m);
            var info = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2");

            var works = GetWorks(info);

            GetWorks(Parser.Parser.ParseTitle("Series Title c180.1")).Should().Equal(first);
            works.Should().Equal(second);
            info.IsTakenByWork(works).Should().BeTrue();
        }
    }
}
