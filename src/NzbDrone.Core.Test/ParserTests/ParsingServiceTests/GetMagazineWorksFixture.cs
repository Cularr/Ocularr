using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetMagazineWorksFixture : CoreTest<ParsingService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private WorkCollection _issues;
        private int _nextId;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series", CleanTitle = "series", Ordering = Order.Chronological, SeriesType = SeriesType.Magazine };
            _seriesWorks = new SeriesWorks();
            _nextId = 0;

            _issues = new WorkCollection { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Magazine, Language = "ja", ForeignCollectionId = Guid.NewGuid() };
            _seriesWorks.Collections.Add(_issues);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(Moq.It.IsAny<string>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(Moq.It.IsAny<string>(), Moq.It.IsAny<int>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(Moq.It.IsAny<List<string>>()))
                  .Returns(new List<int>());
        }

        private Work GivenIssue(decimal number, string releaseDate)
        {
            var work = new Work { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Magazine, Number = number, ReleaseDate = releaseDate, CountType = WorkCountType.Main };
            _seriesWorks.Works.Add(work);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = _issues.Id, WorkId = work.Id });

            return work;
        }

        private static ParsedWorkInfo Parsed()
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", Languages = new List<Language> { Language.Unknown } };
        }

        [Test]
        public void should_match_magazine_issue_by_release_date()
        {
            GivenIssue(1m, "2025-11-03");
            var issue = GivenIssue(2m, "2025-11-10");
            var info = Parsed();
            info.ReleaseDate = "2025-11-10";

            Subject.GetWorks(info, _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_magazine_issue_by_number()
        {
            GivenIssue(1m, "2025-11-03");
            var issue = GivenIssue(2m, "2025-11-10");
            var info = Parsed();
            info.ChapterNumbers = new[] { 2m };

            Subject.GetWorks(info, _series).Should().Equal(issue);
        }

        private Work GivenLabeledIssue(decimal number, string label, string releaseDate = null)
        {
            var work = GivenIssue(number, releaseDate);
            work.NumberLabel = label;

            return work;
        }

        [Test]
        public void should_match_magazine_issue_by_issue_of_the_year()
        {
            GivenLabeledIssue(231m, "14/2014", "2014-07-18");
            var issue = GivenLabeledIssue(232m, "15/2014", "2014-08-01");

            Subject.GetWorks(Parser.Parser.ParseTitle("Young Gangan 2014-15 [ヤングガンガン 2014年15月号 Complete]"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_undated_magazine_issue_by_label()
        {
            GivenLabeledIssue(279m, "8/2017");
            var issue = GivenLabeledIssue(280m, "9/2017");

            Subject.GetWorks(Parser.Parser.ParseTitle("(一般コミック・雑誌) 月刊少年エース 2017年9月号 (comic) monthly shonen ace 2017-9"), _series).Should().Equal(issue);
        }

        [TestCase("週刊ヤングマガジン 2019年36-37号 [Weekly Young Magazine 2019-36-37]")]
        [TestCase("Weekly Young Magazine 2019 W36")]
        public void should_match_double_issue_by_either_label(string postTitle)
        {
            GivenLabeledIssue(1465m, "35/2019", "2019-07-29");
            var issue = GivenLabeledIssue(1466m, "36-37/2019", "2019-08-05");
            GivenLabeledIssue(1467m, "38/2019", "2019-08-19");

            Subject.GetWorks(Parser.Parser.ParseTitle(postTitle), _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_week_number_by_label_not_by_week_date()
        {
            var issue = GivenLabeledIssue(2679m, "32/2024");
            GivenLabeledIssue(2683m, "36-37/2024", "2024-08-05");

            Subject.GetWorks(Parser.Parser.ParseTitle("Weekly Shonen Jump 2024 32# ScanFHD Digital"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_issue_number_and_date_by_label_first()
        {
            var issue = GivenLabeledIssue(2393m, "32/2018");
            GivenLabeledIssue(2392m, "31/2018", "2018-07-09");

            Subject.GetWorks(Parser.Parser.ParseTitle("[Intervención] Weekly Shonen Jump - Vol. 334 [2018-07-09] [No.32 2018]"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_fall_back_to_release_date_when_label_is_unknown()
        {
            GivenIssue(1m, "2026-07-22");
            var issue = GivenIssue(2m, "2026-07-29");

            Subject.GetWorks(Parser.Parser.ParseTitle("週刊少年サンデー 2026年35号（2026年7月29日発売号） [雑誌] [CBZ]"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_magazine_issue_by_cover_month()
        {
            GivenLabeledIssue(327m, "317", "2022-05");
            var issue = GivenLabeledIssue(328m, "318", "2022-06");

            var info = Parsed();
            info.ReleaseDate = "2022-06";

            Subject.GetWorks(info, _series).Should().Equal(issue);
        }

        [Test]
        public void should_match_single_dated_issue_within_cover_month()
        {
            GivenIssue(2m, "2018-06-20");
            var issue = GivenIssue(3m, "2018-08-01");

            Subject.GetWorks(Parser.Parser.ParseTitle("MAD Magazine - August 2018"), _series).Should().Equal(issue);
        }

        [Test]
        public void should_not_guess_between_issues_within_cover_month()
        {
            GivenLabeledIssue(1466m, "36-37/2019", "2019-08-05");
            GivenLabeledIssue(1467m, "38/2019", "2019-08-19");
            GivenLabeledIssue(1405m, "8/2019", "2019-01-21");

            var info = Parsed();
            info.ReleaseDate = "2019-08";

            Subject.GetWorks(info, _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_undated_monthly_issue_by_cover_month()
        {
            GivenLabeledIssue(279m, "8/2017");
            var issue = GivenLabeledIssue(280m, "9/2017");

            var info = Parsed();
            info.ReleaseDate = "2017-09";

            Subject.GetWorks(info, _series).Should().Equal(issue);
        }

        private Work GivenChapter(decimal number)
        {
            var work = new Work { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Chapter, Number = number, CountType = WorkCountType.Main };
            _seriesWorks.Works.Add(work);

            return work;
        }

        private void GivenLinkedSeries(Work bleach, Work onePiece)
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("One Piece"))
                  .Returns(new List<Series> { new Series { Id = 2, Title = "One Piece" } });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("Series"))
                  .Returns(new List<Series> { _series });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(Moq.It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkLink>
                  {
                      new() { WorkId = bleach.Id, SeriesId = 1 },
                      new() { WorkId = bleach.Id, SeriesId = 3 },
                      new() { WorkId = onePiece.Id, SeriesId = 1 },
                      new() { WorkId = onePiece.Id, SeriesId = 2 }
                  });
        }

        [Test]
        public void should_match_chapter_of_the_series_named_in_the_file()
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            GivenLinkedSeries(bleach, onePiece);

            var info = Parsed();
            info.SeriesTitle = "One Piece";
            info.ChapterNumbers = new[] { 823m };

            Subject.GetWorks(info, _series).Should().Equal(onePiece);
        }

        [Test]
        public void should_match_chapter_of_the_linked_series_named_after_the_magazine()
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            GivenLinkedSeries(bleach, onePiece);

            var info = Parser.Parser.ParseTitle("Series - One Piece Ch823.cbz");

            Subject.GetWorks(info, _series).Should().Equal(onePiece);
        }

        [Test]
        public void should_match_chapter_of_the_linked_series_named_with_its_year()
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            GivenLinkedSeries(bleach, onePiece);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("One Piece", 1997))
                  .Returns(new List<Series> { new Series { Id = 2, Title = "One Piece" } });

            var info = Parsed();
            info.SeriesTitle = "Series - One Piece 1997";
            info.SeriesTitleInfo = new SeriesTitleInfo { Title = "Series - One Piece 1997", TitleWithoutYear = "Series - One Piece", Year = 1997 };
            info.ChapterNumbers = new[] { 823m };

            Subject.GetWorks(info, _series).Should().Equal(onePiece);
        }

        [Test]
        public void should_match_chapter_of_the_linked_series_named_by_all_its_titles()
        {
            var bleach = GivenChapter(1m);
            var welcome = GivenChapter(1m);
            GivenLinkedSeries(bleach, welcome);

            var named = new Series { Id = 2, Title = "Welcome", ForeignSeriesId = Guid.NewGuid() };
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle("Welcome")).Returns(new List<Series> { named });
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle("Mairimashita")).Returns(new List<Series> { named });

            var info = Parser.Parser.ParseTitle("Series - Welcome (Mairimashita) Ch001.cbz");

            Subject.GetWorks(info, _series).Should().Equal(welcome);
        }

        [Test]
        public void should_not_take_the_searched_chapter_when_the_title_names_another_series()
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            GivenLinkedSeries(bleach, onePiece);

            _series.ForeignSeriesId = Guid.NewGuid();
            var criteria = new SingleChapterSearchCriteria { Series = _series, SeriesWorks = _seriesWorks, Works = new List<Work> { bleach } };
            var info = Parsed();
            info.SeriesTitle = "One Piece";
            info.ChapterNumbers = new[] { 823m };

            Subject.Map(info, _series.ForeignSeriesId, criteria).Works.Should().Equal(onePiece);

            Mocker.GetMock<IWorkService>().Verify(v => v.GetWorkLinks(Moq.It.IsAny<IEnumerable<int>>()), Moq.Times.Once());
        }

        [Test]
        public void should_not_take_the_searched_labeled_chapter_when_the_title_names_another_series()
        {
            var bleach = GivenChapter(1m);
            var onePiece = GivenChapter(1m);
            bleach.NumberLabel = "1.MU";
            onePiece.NumberLabel = "1.MU";
            GivenLinkedSeries(bleach, onePiece);

            _series.ForeignSeriesId = Guid.NewGuid();
            var criteria = new SingleChapterSearchCriteria { Series = _series, SeriesWorks = _seriesWorks, Works = new List<Work> { bleach } };
            var info = Parsed();
            info.SeriesTitle = "One Piece";
            info.IssueLabel = "1.MU";

            Subject.Map(info, _series.ForeignSeriesId, criteria).Works.Should().Equal(onePiece);
        }

        [Test]
        public void should_not_take_the_searched_dated_chapter_when_the_title_names_another_series()
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            bleach.ReleaseDate = "2016-03-14";
            onePiece.ReleaseDate = "2016-03-14";
            GivenLinkedSeries(bleach, onePiece);

            _series.ForeignSeriesId = Guid.NewGuid();
            var criteria = new SingleChapterSearchCriteria { Series = _series, SeriesWorks = _seriesWorks, Works = new List<Work> { bleach } };
            var info = Parsed();
            info.SeriesTitle = "One Piece";
            info.ReleaseDate = "2016-03-14";

            Subject.Map(info, _series.ForeignSeriesId, criteria).Works.Should().Equal(onePiece);
        }

        [TestCase("Series")]
        [TestCase("Unknown Series")]
        public void should_keep_the_first_chapter_when_the_title_names_no_linked_series(string title)
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            GivenLinkedSeries(bleach, onePiece);

            var info = Parsed();
            info.SeriesTitle = title;
            info.ChapterNumbers = new[] { 823m };

            Subject.GetWorks(info, _series).Should().Equal(bleach);
        }

        [Test]
        public void should_keep_the_first_chapter_when_the_title_names_several_series()
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            GivenLinkedSeries(bleach, onePiece);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("One Piece"))
                  .Returns(new List<Series>());

            var info = Parsed();
            info.SeriesTitle = "One Piece";
            info.ChapterNumbers = new[] { 823m };

            Subject.GetWorks(info, _series).Should().Equal(bleach);
        }

        [Test]
        public void should_look_up_the_named_series_once_per_release()
        {
            var bleach = GivenChapter(823m);
            var onePiece = GivenChapter(823m);
            GivenChapter(824m);
            GivenChapter(824m);
            GivenLinkedSeries(bleach, onePiece);

            var info = Parsed();
            info.SeriesTitle = "One Piece";
            info.ChapterNumbers = new[] { 823m, 824m };

            Subject.GetWorks(info, _series);

            Mocker.GetMock<ISeriesService>().Verify(v => v.FindAllByTitle("One Piece"), Moq.Times.Once());
        }
    }
}
