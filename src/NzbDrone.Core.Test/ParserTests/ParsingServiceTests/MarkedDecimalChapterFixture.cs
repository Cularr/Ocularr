using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class MarkedDecimalChapterFixture : PartialChapterParsingTestBase
    {
        [TestCase("Series Title v01 - Ch.10.1 [Extra]", 10.1)]
        [TestCase("Series Title v01 - Ch.10.4 [SP]", 10.4)]
        [TestCase("Series Title v01 - Ch.10.5 [Omake]", 10.5)]
        [TestCase("Series Title - Ch.10.1 [Extra]", 10.1)]
        [TestCase("Series Title - c010.2 [SP]", 10.2)]
        public void should_match_marked_decimal_to_gutter_extra(string title, decimal number)
        {
            GivenWork(10m);
            var extra = GivenWork(number, WorkCountType.Extra);

            GetWorks(title).Should().Equal(extra);
        }

        [Test]
        public void should_not_match_marked_decimal_to_whole_chapter()
        {
            GivenWork(10m);

            GetWorks("Series Title v01 - Ch.10.1 [Extra]").Should().BeEmpty();
            GetWorks("Series Title - Ch.10.1 [Extra]").Should().BeEmpty();
        }

        [TestCase("Series Title v01 - Ch.10.1 [Extra]")]
        [TestCase("Series Title - Ch.10.1 [Extra]")]
        public void should_match_marked_decimal_to_extra_not_partial_chapter(string title)
        {
            var chapter = GivenWork(10m);
            GivenPartialChapter(chapter, 10.1m);
            var extra = GivenWork(10.1m, WorkCountType.Extra);

            GetWorks(title).Should().Equal(extra);
        }

        [Test]
        public void should_not_match_marked_decimal_to_gutter_partial_chapter()
        {
            var chapter = GivenWork(10m);
            GivenPartialChapter(chapter, 10.1m);

            GetWorks("Series Title - Ch.10.1 [Extra]").Should().BeEmpty();
        }

        private List<Work> MapForSearch(string title, Work searched)
        {
            Series.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010");
            Series.CleanTitle = "seriestitle";

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(Series.Id)).Returns(SeriesWorks);
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int>());

            var criteria = new SingleChapterSearchCriteria { Series = Series, SeriesWorks = SeriesWorks, Works = new[] { searched }.ToList() };

            return Subject.Map(Parser.Parser.ParseTitle(title), Series.ForeignSeriesId, criteria).Works;
        }

        [TestCase("Series Title - Ch.10.1 [Extra]")]
        [TestCase("Series Title - Ch.10.1")]
        [TestCase("Series Title v01 - Ch.10.1")]
        public void should_not_map_decimal_to_searched_partial_chapter_when_extra_exists(string title)
        {
            var chapter = GivenWork(10m);
            var part = GivenPartialChapter(chapter, 10.1m);
            var extra = GivenWork(10.1m, WorkCountType.Extra);

            MapForSearch(title, part).Should().Equal(extra);
        }

        [Test]
        public void should_match_unmarked_decimal_to_gutter_extra()
        {
            GivenWork(10m);
            var extra = GivenWork(10.1m, WorkCountType.Extra);

            GetWorks("Series Title v01 - Ch.10.1").Should().Equal(extra);
        }

        [Test]
        public void should_prefer_gutter_extra_over_partial_chapter_for_unmarked_decimal()
        {
            var chapter = GivenWork(10m);
            GivenPartialChapter(chapter, 10.1m);
            var extra = GivenWork(10.1m, WorkCountType.Extra);

            GetWorks("Series Title v01 - Ch.10.1").Should().Equal(extra);
            GetWorks("Series Title - Ch.10.1").Should().Equal(extra);
        }

        [Test]
        public void should_keep_searched_extra_when_loaded_separately()
        {
            GivenWork(10m);
            GivenWork(10.1m, WorkCountType.Extra);
            var other = new WorkCollection { Id = NextId(), SeriesId = 1, Kind = WorkKind.Chapter, Language = "ja", ForeignCollectionId = Guid.NewGuid() };
            SeriesWorks.Collections.Add(other);
            var otherExtra = new Work { Id = NextId(), SeriesId = 1, Kind = WorkKind.Chapter, Number = 10.1m, CountType = WorkCountType.Extra };
            SeriesWorks.Works.Add(otherExtra);
            SeriesWorks.Members.Add(new WorkCollectionMember { CollectionId = other.Id, WorkId = otherExtra.Id });
            Series.SelectedCollectionId = Chapters.Id;
            var searched = new Work { Id = otherExtra.Id, SeriesId = 1, Kind = WorkKind.Chapter, Number = 10.1m, CountType = WorkCountType.Extra };

            MapForSearch("Series Title - Ch.10.1", searched).Select(w => w.Id).Should().Equal(otherExtra.Id);
        }

        [TestCase("Series Title v01 - Ch.10.1")]
        [TestCase("Series Title - Ch.10.1")]
        public void should_prefer_gutter_extra_on_repeated_lookup(string title)
        {
            var chapter = GivenWork(10m);
            GivenPartialChapter(chapter, 10.1m);
            var extra = GivenWork(10.1m, WorkCountType.Extra);
            var info = Parser.Parser.ParseTitle(title);

            Subject.GetWorks(info, Series, SeriesWorks).Should().Equal(extra);
            Subject.GetWorks(info, Series, SeriesWorks).Should().Equal(extra);
        }

        [Test]
        public void should_keep_title_matching_for_whole_numbered_special()
        {
            GivenWork(1m);
            var titled = GivenWork(20m, WorkCountType.Extra);
            const string title = "[Group] Series Title - 01 - Special - Origins";

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(Series.Id)).Returns(SeriesWorks);
            Mocker.GetMock<IWorkService>().Setup(s => s.FindWorkByTitle(Series.Id, title)).Returns(titled);

            var parsed = Parser.Parser.ParseTitle(title);

            parsed.Special.Should().BeTrue();
            Subject.ParseSpecialChapterTitle(parsed, title, Series).Should().NotBeNull();
        }

        [Test]
        public void should_keep_numbered_special_on_its_partial_chapter()
        {
            var special = GivenWork(5m);
            special.VolumeNumber = 0;
            var part = GivenPartialChapter(special, 5.2m);
            part.VolumeNumber = 0;
            var extra = GivenWork(5.2m, WorkCountType.Extra);
            extra.VolumeNumber = 0;

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title - SP05.2 [Extra].cbz"), Series, SeriesWorks).Should().Equal(part);
        }

        [TestCase("Series Title - Ch.10.1 [Omake]")]
        [TestCase("Series Title - Ch.10.0 [SP]")]
        [TestCase("Series Title - Ch.10.1【Omake】")]
        [TestCase("Series Title - Ch.10.1 【Extra】 - Origins")]
        [TestCase("Series Title - Ch.10.1\u3000[Extra]")]
        public void should_not_match_marked_decimal_by_title_when_number_matches(string title)
        {
            GivenWork(10m);
            GivenWork(10.1m, WorkCountType.Extra);
            var titled = GivenWork(20.5m, WorkCountType.Extra);

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(Series.Id)).Returns(SeriesWorks);
            Mocker.GetMock<IWorkService>().Setup(s => s.FindWorkByTitle(Series.Id, title)).Returns(titled);

            Subject.ParseSpecialChapterTitle(Parser.Parser.ParseTitle(title), title, Series).Should().BeNull();
        }

        [Test]
        public void should_match_unmarked_decimal_to_gutter_partial_chapter()
        {
            var chapter = GivenWork(10m);
            var part = GivenPartialChapter(chapter, 10.1m);

            GetWorks("Series Title v01 - Ch.10.1").Should().Equal(part);
        }

        [Test]
        public void should_keep_unmarked_decimal_as_chapter_part_of_chapter()
        {
            var chapter = GivenWork(10m);
            var info = Parser.Parser.ParseTitle("Series Title v01 - Ch.10.1");

            Subject.GetWorks(info, Series, SeriesWorks).Should().Equal(chapter);
            info.IsChapterPart.Should().BeTrue();
            info.ChapterPart.Should().Be(1);
        }
    }
}
