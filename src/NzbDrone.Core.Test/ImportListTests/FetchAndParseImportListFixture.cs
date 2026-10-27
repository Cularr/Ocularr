using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class FetchAndParseImportListServiceFixture : CoreTest<FetchAndParseImportListService>
    {
        private List<IImportList> _importLists;
        private List<ImportListItemInfo> _listSeries;

        [SetUp]
        public void Setup()
        {
            _importLists = new List<IImportList>();

            Mocker.GetMock<IImportListFactory>()
                  .Setup(v => v.AutomaticAddEnabled(It.IsAny<bool>()))
                  .Returns(_importLists);

            _listSeries = Builder<ImportListItemInfo>.CreateListOfSize(5)
                .Build().ToList();

            Mocker.GetMock<IImportListItemService>()
                  .Setup(v => v.GetAllForLists(It.IsAny<List<int>>()))
                  .Returns(new List<ImportListItemInfo>());

            Mocker.SetConstant<IExternalLinkResolver>(Mocker.Resolve<ExternalLinkResolver>());
        }

        private Mock<IImportList> WithList(int id, bool enabled, bool enabledAuto, ImportListFetchResult fetchResult, TimeSpan? minRefresh = null, int? lastSyncOffset = null, int? syncDeletedCount = null)
        {
            return CreateListResult(id, enabled, enabledAuto, fetchResult, minRefresh, lastSyncOffset, syncDeletedCount);
        }

        private Mock<IImportList> CreateListResult(int id, bool enabled, bool enabledAuto, ImportListFetchResult fetchResult, TimeSpan? minRefresh = null, int? lastSyncOffset = null, int? syncDeletedCount = null)
        {
            var refreshInterval = minRefresh ?? TimeSpan.FromHours(12);
            var importListDefinition = new ImportListDefinition { Id = id, Enable = enabled, EnableAutomaticAdd = enabledAuto, MinRefreshInterval = refreshInterval };

            var mockImportList = new Mock<IImportList>();
            mockImportList.SetupGet(s => s.Definition).Returns(importListDefinition);
            mockImportList.Setup(s => s.Fetch()).Returns(fetchResult);
            mockImportList.SetupGet(s => s.MinRefreshInterval).Returns(refreshInterval);

            DateTime? lastSync = lastSyncOffset.HasValue ? DateTime.UtcNow.AddHours(lastSyncOffset.Value) : null;
            Mocker.GetMock<IImportListStatusService>()
                .Setup(v => v.GetListStatus(id))
                .Returns(new ImportListStatus() { LastInfoSync = lastSync });

            if (syncDeletedCount.HasValue)
            {
                Mocker.GetMock<IImportListItemService>()
                    .Setup(v => v.SyncSeriesForList(It.IsAny<List<ImportListItemInfo>>(), id))
                    .Returns(syncDeletedCount.Value);
            }

            _importLists.Add(mockImportList.Object);

            return mockImportList;
        }

        [Test]
        public void should_skip_recently_fetched_list()
        {
            var fetchResult = new ImportListFetchResult();
            var list = WithList(1, true, true, fetchResult, lastSyncOffset: 0);

            var result = Subject.Fetch();

            list.Verify(f => f.Fetch(), Times.Never());
            result.Series.Count.Should().Be(0);
            result.AnyFailure.Should().BeFalse();
        }

        [Test]
        public void should_skip_recent_and_fetch_good()
        {
            var fetchResult = new ImportListFetchResult();
            var recent = WithList(1, true, true, fetchResult, lastSyncOffset: 0);
            var old = WithList(2, true, true, fetchResult);

            var result = Subject.Fetch();

            recent.Verify(f => f.Fetch(), Times.Never());
            old.Verify(f => f.Fetch(), Times.Once());
            result.AnyFailure.Should().BeFalse();
        }

        [Test]
        public void should_return_failure_if_single_list_fails()
        {
            var fetchResult = new ImportListFetchResult { Series = _listSeries, AnyFailure = true };
            WithList(1, true, true, fetchResult);

            var listResult = Subject.Fetch();
            listResult.AnyFailure.Should().BeTrue();

            Mocker.GetMock<IImportListStatusService>()
                .Verify(v => v.UpdateListSyncStatus(It.IsAny<int>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_return_failure_if_any_list_fails()
        {
            var fetchResult1 = new ImportListFetchResult { Series = _listSeries, AnyFailure = true };
            WithList(1, true, true, fetchResult1);
            var fetchResult2 = new ImportListFetchResult { Series = _listSeries, AnyFailure = false };
            WithList(2, true, true, fetchResult2);

            var listResult = Subject.Fetch();
            listResult.AnyFailure.Should().BeTrue();
        }

        [Test]
        public void should_return_early_if_no_available_lists()
        {
            var listResult = Subject.Fetch();

            Mocker.GetMock<IImportListStatusService>()
                  .Verify(v => v.GetListStatus(It.IsAny<int>()), Times.Never());

            listResult.Series.Count.Should().Be(0);
            listResult.AnyFailure.Should().BeFalse();
        }

        [Test]
        public void should_store_series_if_list_doesnt_fail()
        {
            var listId = 1;
            var fetchResult = new ImportListFetchResult { Series = _listSeries, AnyFailure = false };
            WithList(listId, true, true, fetchResult);

            var listResult = Subject.Fetch();
            listResult.AnyFailure.Should().BeFalse();

            Mocker.GetMock<IImportListStatusService>()
                .Verify(v => v.UpdateListSyncStatus(listId, false), Times.Once());
            Mocker.GetMock<IImportListItemService>()
                .Verify(v => v.SyncSeriesForList(_listSeries, listId), Times.Once());
        }

        [Test]
        public void should_not_store_series_if_list_fails()
        {
            var listId = 1;
            var fetchResult = new ImportListFetchResult { Series = _listSeries, AnyFailure = true };
            WithList(listId, true, true, fetchResult);

            var listResult = Subject.Fetch();
            listResult.AnyFailure.Should().BeTrue();

            Mocker.GetMock<IImportListStatusService>()
                .Verify(v => v.UpdateListSyncStatus(listId, false), Times.Never());
            Mocker.GetMock<IImportListItemService>()
                .Verify(v => v.SyncSeriesForList(It.IsAny<List<ImportListItemInfo>>(), listId), Times.Never());
        }

        [Test]
        public void should_only_store_series_for_lists_that_dont_fail()
        {
            var passedListId = 1;
            var fetchResult1 = new ImportListFetchResult { Series = _listSeries, AnyFailure = false };
            WithList(passedListId, true, true, fetchResult1);
            var failedListId = 2;
            var fetchResult2 = new ImportListFetchResult { Series = _listSeries, AnyFailure = true };
            WithList(failedListId, true, true, fetchResult2);

            var listResult = Subject.Fetch();
            listResult.AnyFailure.Should().BeTrue();

            Mocker.GetMock<IImportListStatusService>()
                .Verify(v => v.UpdateListSyncStatus(passedListId, false), Times.Once());
            Mocker.GetMock<IImportListItemService>()
                .Verify(v => v.SyncSeriesForList(_listSeries, passedListId), Times.Once());
            Mocker.GetMock<IImportListStatusService>()
                .Verify(v => v.UpdateListSyncStatus(failedListId, false), Times.Never());
            Mocker.GetMock<IImportListItemService>()
                .Verify(v => v.SyncSeriesForList(It.IsAny<List<ImportListItemInfo>>(), failedListId), Times.Never());
        }

        [Test]
        public void should_return_all_results_for_all_lists()
        {
            var passedListId = 1;
            var fetchResult1 = new ImportListFetchResult { Series = _listSeries, AnyFailure = false };
            WithList(passedListId, true, true, fetchResult1);
            var secondListId = 2;
            var fetchResult2 = new ImportListFetchResult { Series = _listSeries, AnyFailure = false };
            WithList(secondListId, true, true, fetchResult2);

            var listResult = Subject.Fetch();
            listResult.AnyFailure.Should().BeFalse();
            listResult.Series.Count.Should().Be(5);
        }

        [Test]
        public void should_keep_same_series_from_each_list()
        {
            WithList(1, true, true, new ImportListFetchResult { Series = new List<ImportListItemInfo> { new() { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000007"), Title = "Same" } } });
            WithList(2, true, true, new ImportListFetchResult { Series = new List<ImportListItemInfo> { new() { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000007"), Title = "Same" } } });

            var listResult = Subject.Fetch();

            listResult.Series.Select(s => s.ImportListId).Should().BeEquivalentTo(new[] { 1, 2 });
        }

        [Test]
        public void should_set_removed_flag_if_list_has_removed_items()
        {
            var listId = 1;
            var fetchResult = new ImportListFetchResult { Series = _listSeries, AnyFailure = false };
            WithList(listId, true, true, fetchResult, syncDeletedCount: 500);

            var result = Subject.Fetch();
            result.AnyFailure.Should().BeFalse();

            Mocker.GetMock<IImportListStatusService>()
                .Verify(v => v.UpdateListSyncStatus(listId, true), Times.Once());
        }

        [Test]
        public void should_resolve_baka_id_from_external_id()
        {
            var listId = 1;
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = "Test Series",
                    ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"),
                    ExternalLinks =
                    [
                        new ExternalLink
                        {
                            Name = "AniList",
                            ExternalId = "12345",
                            Url = "https://anilist.co/manga/12345"
                        }
                    ]
                }
            };

            var fetchResult = new ImportListFetchResult { Series = listSeries, AnyFailure = false };
            WithList(listId, true, true, fetchResult);

            Mocker.GetMock<ISearchForNewSeries>()
                .Setup(s => s.SearchForNewSeriesByExternalId("anilist", "12345", It.IsAny<Language>()))
                .Returns(
                [
                    new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000099999"), Title = "Resolved Series" }
                ]);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(1);
            result.Series.First().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000099999"));
            result.Series.First().Title.Should().Be("Resolved Series");

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId("anilist", "12345", It.IsAny<Language>()), Times.Once());
        }

        private void WithExternalLink(string name, string externalId, string url)
        {
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = "Test Series",
                    ExternalLinks = [new ExternalLink { Name = name, ExternalId = externalId, Url = url }]
                }
            };

            WithList(1, true, true, new ImportListFetchResult { Series = listSeries, AnyFailure = false });

            Mocker.GetMock<ISearchForNewSeries>()
                .Setup(s => s.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()))
                .Returns([]);

            Mocker.GetMock<ISearchForNewSeries>()
                .Setup(s => s.SearchForNewSeriesByExternalLink(It.IsAny<Uri>(), It.IsAny<Language>()))
                .Returns([]);
        }

        [Test]
        public void should_send_tracker_name_without_spaces_as_prefix()
        {
            WithExternalLink("Anime News Network", "12345", "https://www.animenewsnetwork.com/encyclopedia/manga.php?id=12345");

            Subject.Fetch();

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId("animenewsnetwork", "12345", It.IsAny<Language>()), Times.Once());
        }

        [Test]
        public void should_look_up_url_when_external_id_is_not_a_valid_identifier()
        {
            WithExternalLink("MangaUpdates", "some/id.1", "https://www.mangaupdates.com/series/some/id.1");

            Subject.Fetch();

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalLink(new Uri("https://www.mangaupdates.com/series/some/id.1"), It.IsAny<Language>()), Times.Once());
            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_look_up_url_when_external_id_ends_with_newline()
        {
            WithExternalLink("AniList", "12345\n", "https://anilist.co/manga/12345");

            Subject.Fetch();

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalLink(new Uri("https://anilist.co/manga/12345"), It.IsAny<Language>()), Times.Once());
        }

        [Test]
        public void should_leave_item_unmapped_when_gutter_lookup_fails()
        {
            WithExternalLink("AniList", "12345", "https://anilist.co/manga/12345");

            Mocker.GetMock<ISearchForNewSeries>()
                .Setup(s => s.SearchForNewSeriesByExternalId("anilist", "12345", It.IsAny<Language>()))
                .Throws(new GutterException("Gutter unavailable"));

            var result = Subject.Fetch();

            result.Series.Should().ContainSingle().Which.ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000000"));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_resolve_baka_id_from_known_external_link_in_database()
        {
            var listId = 1;
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = "Test Series",
                    ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"),
                    ExternalLinks =
                    [
                        new ExternalLink
                        {
                            Name = "AniList",
                            ExternalId = "12345",
                            Url = "https://anilist.co/manga/12345"
                        }
                    ]
                }
            };

            var fetchResult = new ImportListFetchResult { Series = listSeries, AnyFailure = false };
            WithList(listId, true, true, fetchResult);

            Mocker.GetMock<IExternalLinkService>()
                .Setup(s => s.FindSeriesByExternalId("AniList", "12345"))
                .Returns(new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000088888"), Title = "Known Series" });

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(1);
            result.Series.First().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000088888"));
            result.Series.First().Title.Should().Be("Known Series");

            Mocker.GetMock<IExternalLinkService>()
                .Verify(v => v.FindSeriesByExternalId("AniList", "12345"), Times.Once());

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_not_resolve_if_baka_id_already_set()
        {
            var listId = 1;
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = "Test Series",
                    ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000077777"),
                    ExternalLinks =
                    [
                        new ExternalLink
                        {
                            Name = "AniList",
                            ExternalId = "12345",
                            Url = "https://anilist.co/manga/12345"
                        }
                    ]
                }
            };

            var fetchResult = new ImportListFetchResult { Series = listSeries, AnyFailure = false };
            WithList(listId, true, true, fetchResult);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(1);
            result.Series.First().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000077777"));

            Mocker.GetMock<IExternalLinkService>()
                .Verify(v => v.FindSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_not_resolve_if_no_external_links()
        {
            var listId = 1;
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = "Test Series",
                    ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"),
                    ExternalLinks = []
                }
            };

            var fetchResult = new ImportListFetchResult { Series = listSeries, AnyFailure = false };
            WithList(listId, true, true, fetchResult);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(1);
            result.Series.First().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000000"));

            Mocker.GetMock<IExternalLinkService>()
                .Verify(v => v.FindSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_reuse_baka_id_from_stored_list_item()
        {
            var listId = 1;
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = "Test Series",
                    ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000"),
                    ExternalLinks = [new ExternalLink { Name = "AniList", ExternalId = "12345" }]
                }
            };

            Mocker.GetMock<IImportListItemService>()
                .Setup(v => v.GetAllForLists(It.Is<List<int>>(l => l.Single() == listId)))
                .Returns(
                [
                    new ImportListItemInfo
                    {
                        ImportListId = listId,
                        Title = "Stored Series",
                        ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000066666"),
                        ExternalLinks = [new ExternalLink { Name = "AniList", ExternalId = "12345" }]
                    }
                ]);

            var fetchResult = new ImportListFetchResult { Series = listSeries, AnyFailure = false };
            WithList(listId, true, true, fetchResult);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(1);
            result.Series.First().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000066666"));
            result.Series.First().Title.Should().Be("Stored Series");

            Mocker.GetMock<IExternalLinkService>()
                .Verify(v => v.FindSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        private void WithTitleList(bool matchByTitle, string title, int year = 0)
        {
            var listSeries = new List<ImportListItemInfo>
            {
                new ImportListItemInfo
                {
                    Title = title,
                    Year = year,
                    ExternalLinks = [new ExternalLink { Name = "Hardcover", ExternalId = "501", Url = "https://hardcover.app/series/saga" }]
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
            WithTitleList(true, "Saga");
            GivenTitleSearch("Saga",
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Saga of Tanya the Evil", Year = 2010 },
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Saga", Year = 2012 });

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000002"));
            result.Series.Single().Title.Should().Be("Saga");
        }

        [Test]
        public void should_prefer_year_when_several_titles_match()
        {
            WithTitleList(true, "Saga", 2012);
            GivenTitleSearch("Saga",
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Saga", Year = 1999 },
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Saga", Year = 2012 });

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000002"));
        }

        [Test]
        public void should_leave_unresolved_without_exact_title_match()
        {
            WithTitleList(true, "Saga");
            GivenTitleSearch("Saga",
                new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Saga of Tanya the Evil", Year = 2010 });

            var result = Subject.Fetch();

            result.Series.Single().ForeignSeriesId.Should().Be(Guid.Empty);
        }

        [Test]
        public void should_not_search_by_title_for_other_lists()
        {
            WithTitleList(false, "Saga");

            Subject.Fetch();

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }
    }
}
