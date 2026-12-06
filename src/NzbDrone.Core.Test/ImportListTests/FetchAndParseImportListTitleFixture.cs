using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class FetchAndParseImportListTitleFixture : FetchAndParseImportListFixtureBase
    {
        private void WithTitleList(bool matchByTitle, string title, int year = 0)
        {
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = title,
                    Year = year,
                    ExternalLinks = [new ExternalLink { Name = "Hardcover", ExternalId = "501", Url = "https://hardcover.app/series/series-title" }]
                }
            };

            WithList(1, true, true, new ImportListFetchResult { Series = listSeries, AnyFailure = false })
                .SetupGet(s => s.MatchByTitle).Returns(matchByTitle);

            Mocker.GetMock<ISearchForNewSeries>()
                .Setup(s => s.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()))
                .Returns([]);
        }

        private void GivenTitleSearch(string title, params Series[] results)
        {
            Mocker.GetMock<ISearchForNewSeries>()
                .Setup(s => s.SearchForNewSeries(title, It.IsAny<Language>()))
                .Returns(results.ToList());
        }

        [Test]
        public void should_resolve_by_exact_title_when_list_matches_by_title()
        {
            WithTitleList(true, "Series Title");
            GivenTitleSearch("Series Title",
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title of Other Series", Year = 2010 },
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Series Title", Year = 2012 });

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000002"));
            result.Series.Single().Title.Should().Be("Series Title");
        }

        [Test]
        public void should_prefer_year_when_several_titles_match()
        {
            WithTitleList(true, "Series Title", 2012);
            GivenTitleSearch("Series Title",
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title", Year = 1999 },
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Series Title", Year = 2012 });

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000002"));
        }

        [Test]
        public void should_resolve_by_original_title()
        {
            WithTitleList(true, "シリーズタイトル");
            GivenTitleSearch("シリーズタイトル", GivenSeriesResults());

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(new Guid("6a90bbdb-7c24-87e1-b4a8-bc1d5e6d5e15"));
            result.Series.Single().Title.Should().Be("Other Series");
        }

        [Test]
        public void should_resolve_by_translated_title()
        {
            WithTitleList(true, "시리즈 제목");
            GivenTitleSearch("시리즈 제목", GivenSeriesResults());

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(new Guid("6a90bbdb-7c24-87e1-b4a8-bc1d5e6d5e15"));
        }

        private static Series[] GivenSeriesResults()
        {
            return
            [
                new Series
                {
                    ForeignSeriesId = new Guid("bb79da61-3986-837e-ac4a-31813327bd0b"),
                    Title = "シリーズタイトル [Other Series]",
                    Translations = []
                },
                new Series
                {
                    ForeignSeriesId = new Guid("a009d1b9-07e8-83e8-b166-2ad76bf99ddf"),
                    Title = "Other Series: Alternate Title",
                    CleanOriginalTitle = "シリーズタイトル アザー・シリーズ".CleanSeriesTitle(),
                    Translations = [new SeriesTranslation { Language = Language.Korean, Title = "시리즈 제목 대체 제목", CleanTitle = "시리즈 제목 대체 제목".CleanSeriesTitle() }]
                },
                new Series
                {
                    ForeignSeriesId = new Guid("6a90bbdb-7c24-87e1-b4a8-bc1d5e6d5e15"),
                    Title = "Other Series",
                    CleanOriginalTitle = "シリーズタイトル".CleanSeriesTitle(),
                    Translations = [new SeriesTranslation { Language = Language.Korean, Title = "시리즈 제목", CleanTitle = "시리즈 제목".CleanSeriesTitle() }]
                }
            ];
        }

        [Test]
        public void should_leave_unresolved_without_exact_title_match()
        {
            WithTitleList(true, "Series Title");
            GivenTitleSearch("Series Title",
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title of Other Series", Year = 2010 });

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(Guid.Empty);
        }

        [Test]
        public void should_not_search_by_title_for_other_lists()
        {
            WithTitleList(false, "Series Title");

            Subject.Fetch();

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }
    }
}
