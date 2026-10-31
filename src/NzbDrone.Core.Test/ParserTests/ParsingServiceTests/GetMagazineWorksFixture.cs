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
