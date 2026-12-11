using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Works;
using Ocularr.Api.V1.Release;

namespace NzbDrone.Api.Test.Release
{
    [TestFixture]
    public class ParsedWorkInfoResourceMapperFixture
    {
        [Test]
        public void should_map_pack_chapter_numbers()
        {
            var resource = NzbDrone.Core.Parser.Parser.ParseTitle("Series Title v01-17 + 148-224 (2022-2026) (Digital) (1r0n)").ToResource();

            resource.VolumeNumbers.Should().Equal(Enumerable.Range(1, 17));
            resource.PackChapterNumbers.Should().Equal(Enumerable.Range(148, 77).Select(c => (decimal)c));
        }

        [Test]
        public void should_have_no_pack_chapter_numbers_for_single_chapter()
        {
            NzbDrone.Core.Parser.Parser.ParseTitle("Series Title - c150 (WebRip) [MangaRead]").ToResource().PackChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_map_chapter_part_taken_by_partial_chapter_as_whole_work()
        {
            var works = new List<Work> { new Work { Kind = WorkKind.PartialChapter, Number = 67.2m } };

            var resource = NzbDrone.Core.Parser.Parser.ParseTitle("Series Title v11 - Chapter 67 Part 2").ToResource(works);

            resource.ChapterNumbers.Should().Equal(67.2m);
            resource.IsChapterPart.Should().BeFalse();
            resource.ChapterPart.Should().BeNull();
        }
    }
}
