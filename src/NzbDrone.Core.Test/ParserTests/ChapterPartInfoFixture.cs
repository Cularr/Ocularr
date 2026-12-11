using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ChapterPartInfoFixture : CoreTest
    {
        private static Work Chapter(decimal number) => new() { Id = 1, Kind = WorkKind.Chapter, Number = number };

        private static Work Partial(decimal number) => new() { Id = 2, Kind = WorkKind.PartialChapter, Number = number };

        private static Work Extra(decimal number) => new() { Id = 3, Kind = WorkKind.Chapter, Number = number, CountType = WorkCountType.Extra };

        [Test]
        public void should_not_be_chapter_part_when_partial_chapter_takes_named_part()
        {
            var localWork = new LocalWork { FileChapterInfo = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2"), Works = new List<Work> { Partial(180.2m) } };

            localWork.ChapterPartInfo.Should().BeNull();
        }

        [Test]
        public void should_not_be_chapter_part_when_extra_takes_decimal_part()
        {
            var info = new ParsedWorkInfo { ChapterNumbers = new[] { 49m }, IsChapterPart = true, IsDecimalChapterPart = true, ChapterPart = 2 };
            var localWork = new LocalWork { FileChapterInfo = info, Works = new List<Work> { Extra(49.2m) } };

            localWork.ChapterPartInfo.Should().BeNull();
        }

        [Test]
        public void should_stay_chapter_part_on_whole_chapter()
        {
            var localWork = new LocalWork { FileChapterInfo = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2"), Works = new List<Work> { Partial(180.2m) } };

            localWork.Works = new List<Work> { Chapter(180m) };

            localWork.ChapterPartInfo.ChapterPart.Should().Be(2);
        }

        [Test]
        public void should_not_be_chapter_part_of_release_taken_by_partial_chapter()
        {
            var remoteWork = new RemoteWork { ParsedWorkInfo = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2"), Works = new List<Work> { Partial(180.2m) } };

            remoteWork.ChapterPartInfo.Should().BeNull();
        }

        [Test]
        public void should_stay_chapter_part_of_release_on_whole_chapter()
        {
            var remoteWork = new RemoteWork { ParsedWorkInfo = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2"), Works = new List<Work> { Chapter(180m) } };

            remoteWork.ChapterPartInfo.ChapterPart.Should().Be(2);
        }
    }
}
