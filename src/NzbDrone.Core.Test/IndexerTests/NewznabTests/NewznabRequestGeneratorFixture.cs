using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    public class NewznabRequestGeneratorFixture : CoreTest<NewznabRequestGenerator>
    {
        private SingleChapterSearchCriteria _singleChapterSearchCriteria;
        private VolumeSearchCriteria _volumeSearchCriteria;
        private SequentialChapterSearchCriteria _sequentialSearchCriteria;
        private SequentialVolumeSearchCriteria _sequentialVolumeSearchCriteria;
        private NewznabCapabilities _capabilities;

        [SetUp]
        public void SetUp()
        {
            Subject.Definition = new IndexerDefinition
            {
                Name = "Newznab"
            };

            Subject.Settings = new NewznabSettings()
            {
                BaseUrl = "http://127.0.0.1:1234/",
                Categories = new[] { 1, 2 },
                MangaCategories = new[] { 3, 4 },
                ApiKey = "abcd",
            };

            _singleChapterSearchCriteria = new SingleChapterSearchCriteria
            {
                Series = new Comic.Series { TvRageId = 10, BakaId = 20, TvMazeId = 30, ImdbId = "t40", TmdbId = 50 },
                SceneTitles = new List<string> { "Monkey Island" },
                VolumeNumber = 1,
                ChapterNumber = 2
            };

            _volumeSearchCriteria = new VolumeSearchCriteria
            {
                Series = new Comic.Series { TvRageId = 10, BakaId = 20, TvMazeId = 30, ImdbId = "t40", TmdbId = 50 },
                SceneTitles = new List<string> { "Monkey Island" },
                VolumeNumber = 1,
            };

            _sequentialSearchCriteria = new SequentialChapterSearchCriteria()
            {
                Series = new Comic.Series { TvRageId = 10, BakaId = 20, TvMazeId = 30, ImdbId = "t40", TmdbId = 50 },
                SceneTitles = new List<string>() { "Monkey+Island" },
                AbsoluteChapterNumber = 100,
                VolumeNumber = 5,
                ChapterNumber = 4
            };

            _sequentialVolumeSearchCriteria = new SequentialVolumeSearchCriteria()
            {
                Series = new Comic.Series { TvRageId = 10, BakaId = 20, TvMazeId = 30, ImdbId = "t40", TmdbId = 50 },
                SceneTitles = new List<string> { "Monkey Island" },
                VolumeNumber = 3,
            };

            _capabilities = new NewznabCapabilities();

            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Returns(_capabilities);
        }

        [Test]
        public void should_use_all_categories_for_feed()
        {
            var results = Subject.GetRecentRequests();

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("&cat=1,2,3,4&");
        }

        [Test]
        public void should_not_have_duplicate_categories()
        {
            Subject.Settings.Categories = new[] { 1, 2, 3 };

            var results = Subject.GetRecentRequests();

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("&cat=1,2,3,4&");
        }

        [Test]
        public void should_use_only_sequential_categories_for_sequential_search()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(2);

            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("&cat=3,4&");
            pages[1].Url.FullUri.Should().Contain("&cat=3,4&");
        }

        [Test]
        public void should_use_mode_search_for_sequential()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(2);

            results.GetAllTiers().First().First().Url.FullUri.Should().Contain("?t=tvsearch&");
            results.GetAllTiers().Last().First().Url.FullUri.Should().Contain("?t=search&");
        }

        [Test]
        public void should_return_subsequent_pages()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(2);

            var pages = results.GetAllTiers().First().Take(3).ToList();

            pages[0].Url.FullUri.Should().Contain("&offset=0&");
            pages[1].Url.FullUri.Should().Contain("&offset=100&");
            pages[2].Url.FullUri.Should().Contain("&offset=200&");
        }

        [Test]
        public void should_not_get_unlimited_pages()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(2);

            var pages = results.GetAllTiers().First().Take(500).ToList();

            pages.Count.Should().BeLessThan(500);
        }

        [Test]
        public void should_use_only_absolute_numbering_for_sequential_search()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(2);

            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("rid=10&q=100");
            pages[1].Url.FullUri.Should().Contain("q=Monkey%20Island+100");
        }

        [Test]
        public void should_also_use_standard_numbering_for_sequential_search()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetTier(0).Should().HaveCount(4);
            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("rid=10&q=100");
            pages[1].Url.FullUri.Should().Contain("rid=10&volume=5&ep=4");
            pages[2].Url.FullUri.Should().Contain("q=Monkey%20Island+100");
            pages[3].Url.FullUri.Should().Contain("q=Monkey%20Island&volume=5&ep=4");
        }

        [Test]
        public void should_search_by_standard_volume_number()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetTier(0).Should().HaveCount(2);
            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("rid=10&volume=3");
            pages[1].Url.FullUri.Should().Contain("q=Monkey%20Island&volume=3");
        }

        [Test]
        public void should_search_volume_title_alias_without_the_volume_parameter()
        {
            Subject.Settings.SequentialFormatSearch = true;
            _sequentialVolumeSearchCriteria.VolumeSceneTitles = new List<string> { "Monkey Island" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var pages = results.GetAllTiers().Select(t => t.First().Url.FullUri).ToList();

            pages.Should().ContainSingle(p => p.Contains("q="));
            pages.Should().Contain(p => p.Contains("?t=search&") && p.Contains("q=Monkey%20Island") && !p.Contains("volume="));
        }

        [Test]
        public void should_search_volume_title_alias_when_standard_format_search_is_disabled()
        {
            Subject.Settings.SequentialFormatSearch = false;
            _sequentialVolumeSearchCriteria.VolumeSceneTitles = new List<string> { "Monkey Island" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var pages = results.GetAllTiers().Select(t => t.First().Url.FullUri).ToList();

            pages.Should().ContainSingle();
            pages.Should().Contain(p => p.Contains("q=Monkey%20Island") && !p.Contains("volume="));
        }

        [Test]
        public void should_only_search_the_volume_title_without_the_volume_parameter()
        {
            Subject.Settings.SequentialFormatSearch = true;
            _sequentialVolumeSearchCriteria.SceneTitles = new List<string> { "Monkey Island", "Monkey Island Revenge" };
            _sequentialVolumeSearchCriteria.VolumeSceneTitles = new List<string> { "Monkey Island Revenge" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var pages = results.GetAllTiers().Select(t => t.First().Url.FullUri).ToList();

            pages.Should().Contain(p => p.Contains("q=Monkey%20Island&volume=3"));
            pages.Should().Contain(p => p.Contains("q=Monkey%20Island%20Revenge") && !p.Contains("volume="));
        }

        [Test]
        public void should_not_search_by_rid_if_not_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ep" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().NotContain("rid=10");
            page.Url.Query.Should().Contain("q=Monkey");
        }

        [Test]
        public void should_search_by_rid_if_supported()
        {
            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("rid=10");
        }

        [Test]
        public void should_not_search_by_bakaid_if_not_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ep" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().NotContain("rid=10");
            page.Url.Query.Should().Contain("q=Monkey");
        }

        [Test]
        public void should_search_by_bakaid_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "bakaid", "volume", "ep" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("bakaid=20");
        }

        [Test]
        public void should_search_by_tvmaze_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "tvmazeid", "volume", "ep" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("tvmazeid=30");
        }

        [Test]
        public void should_search_by_imdbid_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "imdbid", "volume", "ep" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("imdbid=t40");
        }

        [Test]
        public void should_search_by_tmdb_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "tmdbid", "volume", "ep" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("tmdbid=50");
        }

        [Test]
        public void should_prefer_search_by_bakaid_if_rid_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "bakaid", "rid", "volume", "ep" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("bakaid=20");
            page.Url.Query.Should().NotContain("rid=10");
        }

        [Test]
        public void should_use_aggregrated_id_search_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "bakaid", "rid", "volume", "ep" };
            _capabilities.SupportsAggregateIdSearch = true;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetTier(0).First().First();

            page.Url.Query.Should().Contain("bakaid=20");
            page.Url.Query.Should().Contain("rid=10");
        }

        [Test]
        public void should_not_use_aggregrated_id_search_if_no_ids_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ep" };
            _capabilities.SupportsAggregateIdSearch = true; // Turns true if indexer supplies supportedParams.

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(1);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetTier(0).First().First();

            page.Url.Query.Should().Contain("q=");
        }

        [Test]
        public void should_not_use_aggregrated_id_search_if_no_ids_are_known()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "rid", "volume", "ep" };
            _capabilities.SupportsAggregateIdSearch = true; // Turns true if indexer supplies supportedParams.

            _singleChapterSearchCriteria.Series.TvRageId = 0;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);

            var page = results.GetTier(0).First().First();

            page.Url.Query.Should().Contain("q=");
        }

        [Test]
        public void should_fallback_to_title()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "title", "bakaid", "rid", "volume", "ep" };
            _capabilities.SupportsAggregateIdSearch = true;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(2);

            var pageTier2 = results.GetTier(1).First().First();

            pageTier2.Url.Query.Should().NotContain("bakaid=20");
            pageTier2.Url.Query.Should().NotContain("rid=10");
            pageTier2.Url.Query.Should().NotContain("q=");
            pageTier2.Url.Query.Should().Contain("title=Monkey%20Island");
        }

        [Test]
        public void should_url_encode_title()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "title", "bakaid", "rid", "volume", "ep" };
            _capabilities.SupportsAggregateIdSearch = true;

            _singleChapterSearchCriteria.SceneTitles[0] = "Elith & Little";

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(2);

            var pageTier2 = results.GetTier(1).First().First();

            pageTier2.Url.Query.Should().NotContain("bakaid=20");
            pageTier2.Url.Query.Should().NotContain("rid=10");
            pageTier2.Url.Query.Should().NotContain("q=");
            pageTier2.Url.Query.Should().Contain("title=Elith%20%26%20Little");
        }

        [Test]
        public void should_fallback_to_q()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "bakaid", "rid", "volume", "ep" };
            _capabilities.SupportsAggregateIdSearch = true;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(2);

            var pageTier2 = results.GetTier(1).First().First();

            pageTier2.Url.Query.Should().NotContain("bakaid=20");
            pageTier2.Url.Query.Should().NotContain("rid=10");
            pageTier2.Url.Query.Should().Contain("q=");
        }

        [Test]
        public void should_encode_raw_title()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ep" };
            _capabilities.ComicTextSearchEngine = "raw";
            _singleChapterSearchCriteria.SceneTitles[0] = "Edith & Little";

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(1);

            var pageTier = results.GetTier(0).First().First();

            pageTier.Url.Query.Should().Contain("q=Edith%20%26%20Little");
            pageTier.Url.Query.Should().NotContain(" & ");
            pageTier.Url.Query.Should().Contain("%26");
        }

        [Test]
        public void should_use_clean_title_and_encode()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ep" };
            _capabilities.ComicTextSearchEngine = "sphinx";
            _singleChapterSearchCriteria.SceneTitles[0] = "Edith & Little";

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(1);

            var pageTier = results.GetTier(0).First().First();

            pageTier.Url.Query.Should().Contain("q=Edith%20and%20Little");
            pageTier.Url.Query.Should().Contain("and");
            pageTier.Url.Query.Should().NotContain(" & ");
            pageTier.Url.Query.Should().NotContain("%26");
        }

        [Test]
        public void should_allow_volume_search_even_if_chapter_search_is_not_allowed()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "bakaid", "volume" };

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("bakaid=20");
        }

        [Test]
        public void should_not_allow_volume_search_if_volume_param_is_not_allowed()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "bakaid" };

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);
            results.GetTier(0).Should().HaveCount(0);
        }
    }
}
