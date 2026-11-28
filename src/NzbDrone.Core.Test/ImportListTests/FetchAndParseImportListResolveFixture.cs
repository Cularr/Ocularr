using System;
using System.Collections.Generic;
using System.Linq;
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
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class FetchAndParseImportListResolveFixture : FetchAndParseImportListFixtureBase
    {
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

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Setup(s => s.FindSeriesByLink(It.Is<ExternalLink>(l => l.Name == "AniList" && l.ExternalId == "12345")))
                .Returns(new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000088888"), Title = "Known Series" });

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(1);
            result.Series.First().ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000088888"));
            result.Series.First().Title.Should().Be("Known Series");

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Verify(v => v.FindSeriesByLink(It.Is<ExternalLink>(l => l.Name == "AniList" && l.ExternalId == "12345")), Times.Once());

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

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Verify(v => v.FindSeriesByLink(It.IsAny<ExternalLink>()), Times.Never());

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

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Verify(v => v.FindSeriesByLink(It.IsAny<ExternalLink>()), Times.Never());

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

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Verify(v => v.FindSeriesByLink(It.IsAny<ExternalLink>()), Times.Never());

            Mocker.GetMock<ISearchForNewSeries>()
                .Verify(v => v.SearchForNewSeriesByExternalId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }
    }
}
