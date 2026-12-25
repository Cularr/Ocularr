using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class ReleaseSearchChronologicalFixture : CoreTest<ReleaseSearchService>
    {
        private Series _series;
        private Work _issue;
        private List<SpecialChapterSearchCriteria> _titleCriteria;
        private List<ChronologicalChapterSearchCriteria> _dateCriteria;
        private List<ChronologicalVolumeSearchCriteria> _yearCriteria;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            var indexer = Mocker.GetMock<IIndexer>();
            indexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            indexer.SetupGet(s => s.SupportsSearch).Returns(true);

            _titleCriteria = new List<SpecialChapterSearchCriteria>();
            indexer.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                   .Callback<SpecialChapterSearchCriteria>(_titleCriteria.Add)
                   .ReturnsAsync(new List<ReleaseInfo>());

            _dateCriteria = new List<ChronologicalChapterSearchCriteria>();
            indexer.Setup(v => v.Fetch(It.IsAny<ChronologicalChapterSearchCriteria>()))
                   .Callback<ChronologicalChapterSearchCriteria>(_dateCriteria.Add)
                   .ReturnsAsync(new List<ReleaseInfo>());

            _yearCriteria = new List<ChronologicalVolumeSearchCriteria>();
            indexer.Setup(v => v.Fetch(It.IsAny<ChronologicalVolumeSearchCriteria>()))
                   .Callback<ChronologicalVolumeSearchCriteria>(_yearCriteria.Add)
                   .ReturnsAsync(new List<ReleaseInfo>());

            Mocker.GetMock<IIndexerFactory>().Setup(s => s.AutomaticSearchEnabled(true)).Returns(new List<IIndexer> { indexer.Object });
            Mocker.GetMock<IMakeDownloadDecision>()
                  .Setup(s => s.GetSearchDecision(It.IsAny<List<ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                  .Returns(new List<DownloadDecision>());

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Id = 1)
                                     .With(s => s.Title = "Series Title")
                                     .With(s => s.SeriesType = SeriesType.Magazine)
                                     .With(s => s.Ordering = Order.Chronological)
                                     .With(s => s.Language = Language.English)
                                     .With(s => s.OriginalLanguage = Language.English)
                                     .With(s => s.SelectedCollectionId = null)
                                     .With(s => s.Tags = new HashSet<int>())
                                     .Build();

            _issue = Issue(1, 51, 2024, new DateTime(2024, 11, 18), "Issue Title");

            _seriesWorks = new SeriesWorks();
            _seriesWorks.Works.Add(_issue);

            Mocker.GetMock<ISeriesService>().Setup(v => v.GetSeries(_series.Id)).Returns(_series);
            Mocker.GetMock<IWorkService>().Setup(v => v.GetSeriesWorks(_series.Id)).Returns(_seriesWorks);
            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(It.IsAny<int>(), It.IsAny<Language>()))
                  .Returns(new List<Language> { Language.English });
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>()))
                  .Returns(new List<AlternativeTitle>());
        }

        private Work Issue(int id, int number, int coverYear, DateTime releaseDate, string title)
        {
            return new Work
            {
                Id = id,
                SeriesId = 1,
                Kind = WorkKind.Magazine,
                Number = number,
                VolumeNumber = coverYear,
                Monitored = true,
                Title = title,
                MainTitle = title,
                Titles = title == null ? new List<WorkTitle>() : new List<WorkTitle> { new() { Language = Language.English, Title = title } },
                ReleaseDate = releaseDate.ToString(Work.RELEASE_DATE_FORMAT, CultureInfo.InvariantCulture),
                ReleaseDateUtc = DateTime.SpecifyKind(releaseDate, DateTimeKind.Utc)
            };
        }

        [Test]
        public async Task should_search_dated_issue_by_date_and_issue_title()
        {
            await Subject.WorkSearch(_issue, true, false);

            _dateCriteria.Should().ContainSingle().Which.ReleaseDate.Should().Be(new DateTime(2024, 11, 18));
            _dateCriteria[0].Year.Should().Be(2024);
            _titleCriteria.Should().ContainSingle().Which.ChapterQueryTitles.Should().BeEquivalentTo("Series+Title Issue+Title");
            _titleCriteria[0].Works.Should().Equal(_issue);
        }

        [Test]
        public async Task should_search_dated_issue_by_cover_year()
        {
            var issue = Issue(2, 1, 2025, new DateTime(2024, 12, 2), null);
            _seriesWorks.Works.Add(issue);

            await Subject.WorkSearch(issue, true, false);

            _dateCriteria.Should().ContainSingle().Which.Year.Should().Be(2025);
        }

        [Test]
        public async Task should_only_search_dated_issue_without_title_by_date()
        {
            _issue.Title = null;
            _issue.MainTitle = null;
            _issue.Titles = new List<WorkTitle>();

            await Subject.WorkSearch(_issue, true, false);

            _dateCriteria.Should().ContainSingle();
            _titleCriteria.Should().BeEmpty();
        }

        [Test]
        public async Task should_search_dated_issue_by_localized_title()
        {
            _issue.Title = null;
            _issue.MainTitle = null;
            _issue.Titles = new List<WorkTitle> { new() { Language = Language.English, Title = "Localized Title" } };

            await Subject.WorkSearch(_issue, true, false);

            _titleCriteria.Should().ContainSingle().Which.ChapterQueryTitles.Should().BeEquivalentTo("Series+Title Localized+Title");
        }

        [Test]
        public async Task should_not_search_dated_issue_by_placeholder_title()
        {
            _issue.Title = "Issue 51";
            _issue.MainTitle = "Issue 51";
            _issue.Titles = new List<WorkTitle> { new() { Language = Language.English, Title = "Issue 51" } };

            await Subject.WorkSearch(_issue, true, false);

            _dateCriteria.Should().ContainSingle();
            _titleCriteria.Should().BeEmpty();
        }

        [Test]
        public async Task should_search_issues_of_year_by_cover_year()
        {
            _issue.Title = null;
            _issue.MainTitle = null;
            _issue.Titles = new List<WorkTitle>();

            var firstIssue = Issue(2, 1, 2025, new DateTime(2024, 12, 2), null);

            var secondIssue = Issue(3, 2, 2025, new DateTime(2025, 1, 6), null);

            _seriesWorks.Works.Add(firstIssue);
            _seriesWorks.Works.Add(secondIssue);

            await Subject.YearSearch(_series.Id, 2025, true, true, false);

            _yearCriteria.Should().ContainSingle().Which.Year.Should().Be(2025);
            _yearCriteria[0].Works.Should().BeEquivalentTo(new[] { firstIssue, secondIssue });
            _dateCriteria.Should().BeEmpty();
            _titleCriteria.Should().BeEmpty();
        }

        [Test]
        public async Task should_search_single_issue_of_year_by_date_and_issue_title()
        {
            await Subject.YearSearch(_series.Id, 2024, true, true, false);

            _dateCriteria.Should().ContainSingle().Which.ReleaseDate.Should().Be(new DateTime(2024, 11, 18));
            _dateCriteria[0].Year.Should().Be(2024);
            _titleCriteria.Should().ContainSingle().Which.ChapterQueryTitles.Should().BeEquivalentTo("Series+Title Issue+Title");
        }

        [Test]
        public async Task should_search_issues_of_year_by_year_and_issue_titles()
        {
            var nextIssue = Issue(2, 52, 2024, new DateTime(2024, 11, 25), "Other Issue Title");

            _seriesWorks.Works.Add(nextIssue);

            await Subject.YearSearch(_series.Id, 2024, true, true, false);

            _yearCriteria.Should().ContainSingle().Which.Year.Should().Be(2024);
            _yearCriteria[0].Works.Should().BeEquivalentTo(new[] { _issue, nextIssue });
            _dateCriteria.Should().BeEmpty();
            _titleCriteria.Should().ContainSingle().Which.ChapterQueryTitles.Should().BeEquivalentTo("Series+Title Issue+Title", "Series+Title Other+Issue+Title");
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task should_search_issue_without_exact_date_by_year_and_issue_title(bool onlyIssueOfYear)
        {
            var issue = Issue(2, 5, 2024, new DateTime(2024, 5, 31), "Other Issue Title");
            issue.ReleaseDate = "2024-05";

            _seriesWorks.Works.Add(issue);

            if (onlyIssueOfYear)
            {
                _seriesWorks.Works.Remove(_issue);
            }

            await Subject.YearSearch(_series.Id, 2024, true, true, false);

            _yearCriteria.Should().ContainSingle().Which.Year.Should().Be(2024);
            _yearCriteria[0].Works.Should().BeEquivalentTo(_seriesWorks.Works);
            _dateCriteria.Should().BeEmpty();
            _titleCriteria.Should().ContainSingle().Which.ChapterQueryTitles.Should().Contain("Series+Title Other+Issue+Title");
        }
    }
}
