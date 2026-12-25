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
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    public class NewznabChronologicalSearchFixture : CoreTest<NewznabRequestGenerator>
    {
        private ChronologicalChapterSearchCriteria _chapterSearchCriteria;
        private ChronologicalVolumeSearchCriteria _volumeSearchCriteria;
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

            var series = new Series { SeriesType = SeriesType.Magazine };

            _chapterSearchCriteria = new ChronologicalChapterSearchCriteria
            {
                Series = series,
                SceneTitles = new List<string> { "Series Title" },
                Works = new List<Work> { new Work { Kind = WorkKind.Magazine, Number = 20, VolumeNumber = 2024, ReleaseDate = "2024-05-14" } },
                ReleaseDate = new DateTime(2024, 5, 14),
                Year = 2024
            };

            _volumeSearchCriteria = new ChronologicalVolumeSearchCriteria
            {
                Series = series,
                SceneTitles = new List<string> { "Series Title" },
                Works = new List<Work>
                {
                    new Work { Kind = WorkKind.Magazine, Number = 20, VolumeNumber = 2024, ReleaseDate = "2024-05-14" },
                    new Work { Kind = WorkKind.Magazine, Number = 21, VolumeNumber = 2024, ReleaseDate = "2024-05-21" }
                },
                Year = 2024
            };

            _capabilities = new NewznabCapabilities
            {
                SupportedComicSearchParameters = new[] { "q" }
            };

            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Returns(_capabilities);
        }

        [Test]
        public void should_search_title_and_year_for_issue_when_volume_and_chapter_params_are_not_supported()
        {
            var results = Subject.GetSearchRequests(_chapterSearchCriteria);

            results.Tiers.Should().Be(1);
            results.GetAllTiers().Should().ContainSingle();

            var page = results.GetTier(0).First().First();

            page.Url.FullUri.Should().Contain("?t=search&cat=1,2&").And.EndWith("q=Series%20Title%202024");
        }

        [Test]
        public void should_search_title_and_year_for_year_volume_when_volume_and_chapter_params_are_not_supported()
        {
            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.Tiers.Should().Be(1);
            results.GetAllTiers().Should().ContainSingle();

            var page = results.GetTier(0).First().First();

            page.Url.FullUri.Should().Contain("?t=search&cat=1,2&").And.EndWith("q=Series%20Title%202024");
        }

        [Test]
        public void should_search_issue_year_for_issue_on_sale_in_previous_year()
        {
            _chapterSearchCriteria.ReleaseDate = new DateTime(2024, 12, 2);
            _chapterSearchCriteria.Year = 2025;

            var results = Subject.GetSearchRequests(_chapterSearchCriteria);

            results.GetAllTiers().Select(r => r.First().Url.FullUri).Should().ContainSingle()
                .Which.Should().EndWith("q=Series%20Title%202025");
        }

        [Test]
        public void should_search_cover_year_of_year_volume_when_issues_are_on_sale_in_previous_year()
        {
            _volumeSearchCriteria.Year = 2025;
            _volumeSearchCriteria.Works = new List<Work>
            {
                new Work { Kind = WorkKind.Magazine, Number = 1, VolumeNumber = 2025, ReleaseDate = "2024-12-02" },
                new Work { Kind = WorkKind.Magazine, Number = 2, VolumeNumber = 2025, ReleaseDate = "2025-01-06" }
            };

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.GetAllTiers().Select(r => r.First().Url.FullUri).Should().ContainSingle()
                .Which.Should().EndWith("q=Series%20Title%202025");
        }

        [Test]
        public void should_search_release_year_for_chronological_chapter()
        {
            _chapterSearchCriteria.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 20, VolumeNumber = 3, ReleaseDate = "2024-05-14" } };

            var results = Subject.GetSearchRequests(_chapterSearchCriteria);

            results.GetAllTiers().Select(r => r.First().Url.FullUri).Should().ContainSingle()
                .Which.Should().EndWith("q=Series%20Title%202024");
        }

        [Test]
        public void should_search_by_date_when_volume_and_chapter_params_are_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ch" };

            var results = Subject.GetSearchRequests(_chapterSearchCriteria);

            results.Tiers.Should().Be(1);

            var page = results.GetTier(0).First().First();

            page.Url.FullUri.Should().Contain("?t=tvsearch&").And.Contain("&volume=2024&ch=05/14");
        }

        [Test]
        public void should_search_by_year_when_volume_and_chapter_params_are_supported()
        {
            _capabilities.SupportedComicSearchParameters = new[] { "q", "volume", "ch" };

            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.Tiers.Should().Be(1);

            var page = results.GetTier(0).First().First();

            page.Url.FullUri.Should().Contain("?t=tvsearch&").And.Contain("&volume=2024").And.NotContain("&ch=");
        }

        [Test]
        public void should_not_search_issue_when_text_search_is_not_supported()
        {
            _capabilities.SupportedSearchParameters = null;

            Subject.GetSearchRequests(_chapterSearchCriteria).GetAllTiers().Should().BeEmpty();
        }

        [Test]
        public void should_not_search_year_volume_when_text_search_is_not_supported()
        {
            _capabilities.SupportedSearchParameters = null;

            Subject.GetSearchRequests(_volumeSearchCriteria).GetAllTiers().Should().BeEmpty();
        }
    }
}
