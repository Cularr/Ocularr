using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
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
            _series = new Series { Id = 1, Title = "Series", Ordering = Order.Chronological, SeriesType = SeriesType.Magazine };
            _seriesWorks = new SeriesWorks();
            _nextId = 0;

            _issues = new WorkCollection { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Magazine, Language = "ja", ForeignCollectionId = Guid.NewGuid() };
            _seriesWorks.Collections.Add(_issues);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);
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
    }
}
