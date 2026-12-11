using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    public partial class GetMagazineWorksFixture
    {
        private Work GivenYearVolume(int year, params Work[] issues)
        {
            var volume = new Work { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Volume, Number = year, CountType = WorkCountType.Main };
            _seriesWorks.Works.Add(volume);

            foreach (var issue in issues)
            {
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = issue.Id, Position = (int)issue.Number });
            }

            return volume;
        }

        [Test]
        public void should_match_issue_of_the_year_under_year_volume()
        {
            GivenYearVolume(2025, GivenLabeledIssue(12m, "12"));
            var issue = GivenLabeledIssue(12m, "12");
            GivenYearVolume(2026, GivenLabeledIssue(11m, "11"), issue);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title 2026-12 [シリーズタイトル 2026年12号]"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_issue_number_in_year_volume_of_cover_year()
        {
            GivenYearVolume(2023, GivenLabeledIssue(5m, "5"));
            var issue = GivenLabeledIssue(5m, "5");
            GivenYearVolume(2024, issue);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title Magazine #005 (2024) (Digital)"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_not_guess_year_of_issue_number_without_year()
        {
            GivenYearVolume(2023, GivenLabeledIssue(5m, "5"));
            GivenYearVolume(2024, GivenLabeledIssue(5m, "5"));
            var info = Parsed();
            info.ChapterNumbers = new[] { 5m };

            Subject.GetWorks(info, _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_issue_number_in_year_volume_of_title_year()
        {
            GivenYearVolume(2025, GivenLabeledIssue(12m, "12"));
            var issue = GivenLabeledIssue(12m, "12");
            GivenYearVolume(2026, issue);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title 2026 #12"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_issue_number_in_year_volume_of_tagged_volume()
        {
            GivenYearVolume(2023, GivenLabeledIssue(5m, "5"));
            var issue = GivenLabeledIssue(5m, "5");
            GivenYearVolume(2024, issue);
            var info = Parsed();
            info.VolumeNumbers = [2024];
            info.AbsoluteChapterNumbers = new[] { 5m };

            Subject.GetWorks(info, _series).Should().Equal(issue);
        }

        [Test]
        public void should_not_match_issue_number_of_other_year_when_only_one_exists()
        {
            GivenYearVolume(2025, GivenLabeledIssue(1m, "1"));

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title Magazine #001 (2026) (Digital)"), _series).Should().BeEmpty();
        }

        [Test]
        public void should_not_fall_back_to_chapter_when_issue_year_is_unknown()
        {
            GivenYearVolume(2023, GivenLabeledIssue(12m, "12"));
            GivenYearVolume(2024, GivenLabeledIssue(12m, "12"));
            _seriesWorks.Works.Add(new Work { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Chapter, Number = 12, CountType = WorkCountType.Main });
            var info = Parsed();
            info.AbsoluteChapterNumbers = new[] { 12m };

            Subject.GetWorks(info, _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_issue_number_by_release_date_when_years_are_ambiguous()
        {
            GivenYearVolume(2025, GivenLabeledIssue(1m, "1", "2024-12-02"));
            var issue = GivenLabeledIssue(1m, "1", "2025-12-01");
            GivenYearVolume(2026, issue);
            var info = Parsed();
            info.AbsoluteChapterNumbers = new[] { 1m };
            info.ReleaseDate = "2025-12-01";

            Subject.GetWorks(info, _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_chapter_of_linked_series_when_issue_number_repeats_across_years()
        {
            var seriestitle = GivenChapter(1m);
            var linkedWork = GivenChapter(1m);
            GivenLinkedSeries(seriestitle, linkedWork);
            GivenYearVolume(2025, GivenLabeledIssue(1m, "1"));
            GivenYearVolume(2026, GivenLabeledIssue(1m, "1"));

            Subject.GetWorks(Parser.Parser.ParseTitle("Series - Series Title Ch001.cbz"), _series).Should().Equal(linkedWork);
        }

        [Test]
        public void should_prefer_issue_of_the_year_over_chapter_with_the_same_number()
        {
            GivenChapter(5m);
            GivenYearVolume(2023, GivenLabeledIssue(5m, "5"));
            var issue = GivenLabeledIssue(5m, "5");
            GivenYearVolume(2024, issue);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title Magazine #005 (2024) (Digital)"), _series).Should().Equal(issue);
        }

        [TestCase("Series Title (2010) #12")]
        [TestCase("Series Title [2010] #12.cbz")]
        [TestCase("Series Title v2010 #012.cbz")]
        public void should_not_take_start_year_of_series_as_issue_year(string title)
        {
            GivenYearVolume(2010, GivenLabeledIssue(12m, "12"));
            GivenYearVolume(2026, GivenLabeledIssue(12m, "12"));

            Subject.GetWorks(Parser.Parser.ParseTitle(title), _series).Should().BeEmpty();
        }
    }
}
