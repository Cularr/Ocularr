using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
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
                Series = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010") },
                SceneTitles = new List<string> { "Monkey Island" },
                VolumeNumber = 1,
                ChapterNumber = 2
            };

            _volumeSearchCriteria = new VolumeSearchCriteria
            {
                Series = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010") },
                SceneTitles = new List<string> { "Monkey Island" },
                VolumeNumber = 1,
            };

            _sequentialSearchCriteria = new SequentialChapterSearchCriteria
            {
                Series = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010"), SeriesType = SeriesType.Manga },
                SceneTitles = new List<string>() { "Monkey+Island" },
                AbsoluteChapterNumber = 100,
                VolumeNumber = 5,
                ChapterNumber = 4
            };

            _sequentialVolumeSearchCriteria = new SequentialVolumeSearchCriteria()
            {
                Series = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010"), SeriesType = SeriesType.Manga },
                SceneTitles = new List<string> { "Monkey Island" },
                VolumeNumber = 3,
            };

            _capabilities = new NewznabCapabilities
            {
                SupportedComicSearchParameters = new[] { "q", "gutterid", "volume", "ch" }
            };

            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Returns(_capabilities);

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Setup(s => s.FindBySeriesIdAndName(It.IsAny<int>(), "MyAnimeList"))
                .Returns(new ExternalLink { ExternalId = "20" });

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Setup(s => s.FindBySeriesIdAndName(It.IsAny<int>(), "AniList"))
                .Returns(new ExternalLink { ExternalId = "30" });

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Setup(s => s.FindBySeriesIdAndName(It.IsAny<int>(), "MangaUpdates"))
                .Returns(new ExternalLink { ExternalId = "40" });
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

            results.GetAllTiers().Should().HaveCount(4);

            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages.Should().OnlyContain(p => p.Url.FullUri.Contains("&cat=3,4&"));
        }

        [Test]
        public void should_use_manga_categories_for_manga_volume_search()
        {
            _volumeSearchCriteria.Series.SeriesType = SeriesType.Manga;

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.GetAllTiers().Select(r => r.First().Url.FullUri)
                   .Should().OnlyContain(u => u.Contains("&cat=3,4&"));
        }

        [Test]
        public void should_use_standard_categories_for_comic_volume_search()
        {
            _volumeSearchCriteria.Series.SeriesType = SeriesType.Comic;

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.GetAllTiers().Select(r => r.First().Url.FullUri)
                   .Should().OnlyContain(u => u.Contains("&cat=1,2&"));
        }

        [Test]
        public void should_use_mode_search_for_sequential()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(4);

            results.GetAllTiers().First().First().Url.FullUri.Should().Contain("?t=tvsearch&");
            results.GetAllTiers().Last().First().Url.FullUri.Should().Contain("?t=search&");
        }

        [Test]
        public void should_return_subsequent_pages()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(4);

            var pages = results.GetAllTiers().First().Take(3).ToList();

            pages[0].Url.FullUri.Should().Contain("&offset=0&");
            pages[1].Url.FullUri.Should().Contain("&offset=100&");
            pages[2].Url.FullUri.Should().Contain("&offset=200&");
        }

        [Test]
        public void should_not_get_unlimited_pages()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(4);

            var pages = results.GetAllTiers().First().Take(500).ToList();

            pages.Count.Should().BeLessThan(500);
        }

        [Test]
        public void should_use_only_chapter_numbering_for_sequential_search()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(4);

            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().EndWith("gutterid=00000000-0000-0000-0000-000000000010&q=04");
            pages[1].Url.FullUri.Should().EndWith("gutterid=00000000-0000-0000-0000-000000000010&q=004");
            pages[2].Url.FullUri.Should().EndWith("q=Monkey%20Island+04");
            pages[3].Url.FullUri.Should().EndWith("q=Monkey%20Island+004");
        }

        [TestCase(12, "12", "012")]
        [TestCase(99, "99", "099")]
        public void should_search_both_paddings_for_two_digit_numbers(int number, string plain, string padded)
        {
            _sequentialSearchCriteria.ChapterNumber = number;

            var pages = Subject.GetSearchRequests(_sequentialSearchCriteria).GetTier(0).Select(t => t.First()).ToList();

            pages.Should().HaveCount(4);
            pages[2].Url.FullUri.Should().EndWith($"q=Monkey%20Island+{plain}");
            pages[3].Url.FullUri.Should().EndWith($"q=Monkey%20Island+{padded}");
        }

        [Test]
        public void should_search_one_padding_for_three_digit_numbers()
        {
            _sequentialSearchCriteria.ChapterNumber = 100;

            var pages = Subject.GetSearchRequests(_sequentialSearchCriteria).GetTier(0).Select(t => t.First()).ToList();

            pages.Should().HaveCount(2);
            pages[0].Url.FullUri.Should().EndWith("gutterid=00000000-0000-0000-0000-000000000010&q=100");
            pages[1].Url.FullUri.Should().EndWith("q=Monkey%20Island+100");
        }

        [Test]
        public void should_keep_decimal_chapter_number_for_sequential_search()
        {
            _sequentialSearchCriteria.ChapterNumber = 12.5m;

            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().EndWith("gutterid=00000000-0000-0000-0000-000000000010&q=12.5");
            pages[1].Url.FullUri.Should().EndWith("gutterid=00000000-0000-0000-0000-000000000010&q=012.5");
            pages[2].Url.FullUri.Should().EndWith("q=Monkey%20Island+12.5");
            pages[3].Url.FullUri.Should().EndWith("q=Monkey%20Island+012.5");
        }

        [Test]
        public void should_also_use_standard_numbering_for_sequential_search()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetTier(0).Should().HaveCount(6);
            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().EndWith("gutterid=00000000-0000-0000-0000-000000000010&q=04");
            pages[1].Url.FullUri.Should().EndWith("gutterid=00000000-0000-0000-0000-000000000010&q=004");
            pages[2].Url.FullUri.Should().Contain("gutterid=00000000-0000-0000-0000-000000000010&volume=5&ch=4");
            pages[3].Url.FullUri.Should().EndWith("q=Monkey%20Island+04");
            pages[4].Url.FullUri.Should().EndWith("q=Monkey%20Island+004");
            pages[5].Url.FullUri.Should().Contain("q=Monkey%20Island&volume=5&ch=4");
        }

        [Test]
        public void should_search_by_standard_volume_number()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetTier(0).Should().HaveCount(2);
            var pages = results.GetTier(0).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("gutterid=00000000-0000-0000-0000-000000000010&volume=3");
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
        public void should_use_text_volume_search_when_standard_format_search_is_disabled()
        {
            Subject.Settings.SequentialFormatSearch = false;

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var pages = results.GetAllTiers().Select(t => t.First().Url.FullUri).ToList();

            pages.Should().Contain(p => p.Contains("?t=search&") && p.Contains("q=Monkey%20Island%20v03"));
            pages.Should().NotContain(p => p.Contains("volume="));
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
        public void should_not_search_by_bakaid_if_not_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ch" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().NotContain("gutterid=00000000-0000-0000-0000-000000000010");
            page.Url.Query.Should().Contain("q=Monkey");
        }

        [Test]
        public void should_search_by_bakaid_if_supported()
        {
            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("gutterid=00000000-0000-0000-0000-000000000010");
        }

        [Test]
        public void should_search_by_malid_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "malid", "volume", "ch" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("malid=20");
        }

        [Test]
        public void should_search_by_anilistid_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "anilistid", "volume", "ch" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("anilistid=30");
        }

        [Test]
        public void should_search_by_mangaupdatesid_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "mangaupdatesid", "volume", "ch" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("mangaupdatesid=40");
        }

        [Test]
        public void should_prefer_bakaid_over_malid_if_both_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "gutterid", "malid", "volume", "ch" };

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("gutterid=00000000-0000-0000-0000-000000000010");
            page.Url.Query.Should().NotContain("malid=20");
        }

        [Test]
        public void should_use_aggregrated_id_search_if_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "gutterid", "malid", "volume", "ch" };
            _capabilities.SupportsAggregateIdSearch = true;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetTier(0).First().First();

            page.Url.Query.Should().Contain("gutterid=00000000-0000-0000-0000-000000000010");
            page.Url.Query.Should().Contain("malid=20");
        }

        [Test]
        public void should_not_use_aggregrated_id_search_if_no_ids_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ch" };
            _capabilities.SupportsAggregateIdSearch = true;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(1);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetTier(0).First().First();

            page.Url.Query.Should().Contain("q=");
        }

        [Test]
        public void should_not_use_aggregrated_id_search_if_no_ids_are_known()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "gutterid", "volume", "ch" };
            _capabilities.SupportsAggregateIdSearch = true;

            _singleChapterSearchCriteria.Series.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000000");

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Setup(s => s.FindBySeriesIdAndName(It.IsAny<int>(), It.IsAny<string>()))
                .Returns((ExternalLink)null);

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);

            var page = results.GetTier(0).First().First();

            page.Url.Query.Should().Contain("q=");
        }

        [Test]
        public void should_fallback_to_title()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "title", "gutterid", "malid", "volume", "ch" };
            _capabilities.SupportsAggregateIdSearch = true;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(2);

            var pageTier2 = results.GetTier(1).First().First();

            pageTier2.Url.Query.Should().NotContain("gutterid=00000000-0000-0000-0000-000000000010");
            pageTier2.Url.Query.Should().NotContain("malid=20");
            pageTier2.Url.Query.Should().NotContain("q=");
            pageTier2.Url.Query.Should().Contain("title=Monkey%20Island");
        }

        [Test]
        public void should_url_encode_title()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "title", "gutterid", "malid", "volume", "ch" };
            _capabilities.SupportsAggregateIdSearch = true;

            _singleChapterSearchCriteria.SceneTitles[0] = "Elith & Little";

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(2);

            var pageTier2 = results.GetTier(1).First().First();

            pageTier2.Url.Query.Should().NotContain("gutterid=00000000-0000-0000-0000-000000000010");
            pageTier2.Url.Query.Should().NotContain("malid=20");
            pageTier2.Url.Query.Should().NotContain("q=");
            pageTier2.Url.Query.Should().Contain("title=Elith%20%26%20Little");
        }

        [Test]
        public void should_fallback_to_q()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "gutterid", "malid", "volume", "ch" };
            _capabilities.SupportsAggregateIdSearch = true;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);
            results.Tiers.Should().Be(2);

            var pageTier2 = results.GetTier(1).First().First();

            pageTier2.Url.Query.Should().NotContain("gutterid=00000000-0000-0000-0000-000000000010");
            pageTier2.Url.Query.Should().NotContain("malid=20");
            pageTier2.Url.Query.Should().Contain("q=");
        }

        [Test]
        public void should_encode_raw_title()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ch" };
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
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ch" };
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
            _capabilities.SupportedComicSearchParameters = new[] { "q", "gutterid", "volume" };

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);
            results.GetTier(0).Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("gutterid=00000000-0000-0000-0000-000000000010");
        }

        [Test]
        public void should_use_text_volume_search_if_volume_param_is_not_allowed()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "gutterid" };

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            var tier0 = results.GetTier(0).Select(t => t.First().Url.FullUri).ToList();
            var tier1 = results.GetTier(1).Select(t => t.First().Url.FullUri).ToList();

            tier0.Should().HaveCount(2);
            tier0[0].Should().Contain("?t=search&").And.Contain("q=Monkey%20Island%20v01");
            tier0[1].Should().Contain("q=Monkey%20Island%20vol%2001");
            tier1.Should().ContainSingle().Which.Should().EndWith("q=Monkey%20Island");
        }

        [Test]
        public void should_use_text_volume_search_for_generic_tv_search_caps()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "season", "ep" };
            _sequentialVolumeSearchCriteria.Series.SeriesType = SeriesType.Manhwa;

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var tier0 = results.GetTier(0).Select(t => t.First().Url.FullUri).ToList();

            tier0.Should().Contain(p => p.Contains("?t=search&cat=3,4&") && p.Contains("q=Monkey%20Island%20v03"));
            tier0.Should().Contain(p => p.Contains("q=Monkey%20Island%20vol%2003"));
            results.GetTier(1).Single().First().Url.FullUri.Should().EndWith("q=Monkey%20Island");
        }

        [Test]
        public void should_use_text_chapter_search_for_generic_tv_search_caps()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "season", "ep" };
            _singleChapterSearchCriteria.ChapterNumber = 12;

            var results = Subject.GetSearchRequests(_singleChapterSearchCriteria);

            var urls = results.GetTier(0).Select(t => t.First().Url.FullUri).ToList();

            urls.Should().HaveCount(2);
            urls[0].Should().Contain("?t=search&").And.EndWith("q=Monkey%20Island%2012");
            urls[1].Should().EndWith("q=Monkey%20Island%20012");
        }

        [Test]
        public void should_use_search_mode_for_feed_on_generic_indexers()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "season", "ep" };

            var page = Subject.GetRecentRequests().GetAllTiers().Single().First();

            page.Url.FullUri.Should().Contain("?t=search&cat=1,2,3,4&");
        }

        [Test]
        public void should_use_general_categories_for_manga_when_no_manga_categories_set()
        {
            Subject.Settings.MangaCategories = [];

            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetTier(0).First().First().Url.FullUri.Should().Contain("&cat=1,2&");
        }

        [Test]
        public void should_not_send_native_script_titles_when_a_romanized_title_exists()
        {
            Subject.Settings.SequentialFormatSearch = false;
            _sequentialVolumeSearchCriteria.SceneTitles = new List<string> { "Monkey Island", "モンキーアイランド" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var pages = results.GetAllTiers().Select(t => t.First().Url.FullUri).ToList();

            pages.Should().NotBeEmpty();
            pages.Should().OnlyContain(p => p.Contains("Monkey%20Island"));
        }

        [Test]
        public void should_keep_fullwidth_latin_titles()
        {
            Subject.Settings.SequentialFormatSearch = false;
            _sequentialVolumeSearchCriteria.SceneTitles = new List<string> { "Monkey Island", "ＭＯＮＫＥＹ" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetAllTiers().Select(t => t.First().Url.FullUri).Should().Contain(p => p.Contains("%EF%BC%AD"));
        }

        [Test]
        public void should_send_native_script_title_when_no_romanized_title_exists()
        {
            Subject.Settings.SequentialFormatSearch = false;
            _sequentialVolumeSearchCriteria.SceneTitles = new List<string> { "モンキーアイランド" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetAllTiers().Should().NotBeEmpty();
        }

        private SpecialChapterSearchCriteria GivenTitleProbe()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "season", "ep" };

            return new SpecialChapterSearchCriteria
            {
                Series = _sequentialSearchCriteria.Series,
                SceneTitles = new List<string> { "Edith & Little" },
                ChapterQueryTitles = new[] { "Edith+and+Little" },
                SinglePage = true
            };
        }

        [Test]
        public void should_fetch_only_one_page_for_single_page_title_search()
        {
            var requests = Subject.GetSearchRequests(GivenTitleProbe()).GetAllTiers().ToList();

            requests.Should().ContainSingle();
            requests.Single().Should().ContainSingle().Which.Url.FullUri.Should().EndWith("q=Edith%20and%20Little");
        }

        [Test]
        public void should_include_raw_titles_in_title_probe_for_raw_search_engines()
        {
            var criteria = GivenTitleProbe();
            _capabilities.TextSearchEngine = "raw";

            var requests = Subject.GetSearchRequests(criteria).GetAllTiers().Select(r => r.Single().Url.FullUri).ToList();

            requests.Should().HaveCount(2);
            requests.Should().Contain(u => u.EndsWith("q=Edith%20%26%20Little"));
            requests.Should().Contain(u => u.EndsWith("q=Edith%20and%20Little"));
        }

        [Test]
        public void should_not_probe_indexers_with_structured_chapter_search()
        {
            var criteria = GivenTitleProbe();
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ch" };

            Subject.GetSearchRequests(criteria).GetAllTiers().Should().BeEmpty();
        }

        [Test]
        public void should_not_probe_indexers_that_search_by_id()
        {
            var criteria = GivenTitleProbe();
            _capabilities.SupportedComicSearchParameters = new[] { "q", "gutterid", "volume", "ch" };

            Subject.GetSearchRequests(criteria).GetAllTiers().Should().BeEmpty();
        }

        [Test]
        public void should_page_title_search_by_default()
        {
            var criteria = new SpecialChapterSearchCriteria
            {
                Series = _sequentialSearchCriteria.Series,
                SceneTitles = new List<string> { "Monkey Island" },
                ChapterQueryTitles = new[] { "Monkey+Island" }
            };

            Subject.GetSearchRequests(criteria).GetAllTiers().Single().Take(3).Should().HaveCount(3);
        }
    }
}
