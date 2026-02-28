using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.BroadcastheNet;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.BroadcastheNetTests
{
    public class BroadcastheNetRequestGeneratorFixture : CoreTest<BroadcastheNetRequestGenerator>
    {
        private Series _series;

        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new BroadcastheNetSettings
            {
                BaseUrl = "https://api.broadcasthe.net/",
                ApiKey = "abc"
            };

            Subject.PageSize = 100;

            _series = new Series { BakaId = 433335 };
        }

        private SingleChapterSearchCriteria SingleChapter(int volumeNumber, params int[] chapterNumbers)
        {
            return new SingleChapterSearchCriteria
            {
                Series = _series,
                SceneTitles = new List<string> { "Series Title" },
                VolumeNumber = volumeNumber,
                ChapterNumber = chapterNumbers.First(),
                Chapters = chapterNumbers
                    .Select(e => new Chapter { VolumeNumber = volumeNumber, ChapterNumber = e })
                    .ToList()
            };
        }

        private static List<string> QueriedNames(IndexerPageableRequestChain chain, int tier)
        {
            return chain.GetTier(tier)
                .Select(pageable => pageable.First().HttpRequest.ContentSummary)
                .ToList();
        }

        [Test]
        public void should_search_for_three_digit_chapter_number_in_the_same_request()
        {
            var results = Subject.GetSearchRequests(SingleChapter(1, 99));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(1);
            QueriedNames(results, 0).First().Should().Contain(@"""Name"":""S01%E%99%""");
        }

        [TestCase(1, "S01%E%01%")]
        [TestCase(9, "S01%E%09%")]
        [TestCase(97, "S01%E%97%")]
        [TestCase(99, "S01%E%99%")]
        public void should_wildcard_chapter_numbers_below_one_hundred(int chapterNumber, string expected)
        {
            var results = Subject.GetSearchRequests(SingleChapter(1, chapterNumber));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(1);
            QueriedNames(results, 0).First().Should().Contain($@"""Name"":""{expected}""");
        }

        [TestCase(100, "S01%E100%")]
        [TestCase(101, "S01%E101%")]
        [TestCase(999, "S01%E999%")]
        public void should_not_wildcard_chapter_numbers_over_ninety_nine(int chapterNumber, string expected)
        {
            var results = Subject.GetSearchRequests(SingleChapter(1, chapterNumber));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(1);
            QueriedNames(results, 0).First().Should().Contain($@"""Name"":""{expected}""");
        }

        [Test]
        public void should_only_wildcard_the_chapters_below_one_hundred_of_a_multi_chapter_search()
        {
            var results = Subject.GetSearchRequests(SingleChapter(1, 99, 100));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(2);
            QueriedNames(results, 0)[0].Should().Contain(@"""Name"":""S01%E%99%""");
            QueriedNames(results, 0)[1].Should().Contain(@"""Name"":""S01%E100%""");
        }

        [Test]
        public void should_not_search_without_a_baka_or_tvrage_id()
        {
            _series.BakaId = 0;

            var results = Subject.GetSearchRequests(SingleChapter(1, 99));

            results.GetAllTiers().Should().BeEmpty();
        }

        [Test]
        public void should_not_change_volume_search()
        {
            var criteria = new VolumeSearchCriteria
            {
                Series = _series,
                SceneTitles = new List<string> { "Series Title" },
                VolumeNumber = 1,
                Chapters = new List<Chapter> { new Chapter { VolumeNumber = 1, ChapterNumber = 99 } }
            };

            var results = Subject.GetSearchRequests(criteria);

            results.Tiers.Should().Be(1);
            var names = QueriedNames(results, 0);
            names.Should().HaveCount(2);
            names[0].Should().Contain(@"""Name"":""Volume 1%""");

            // the volume wildcard already matches three digit chapter numbers
            names[1].Should().Contain(@"""Name"":""S01E%""");
        }

        [TestCase(99, "S01E%99")]
        [TestCase(100, "S01E100")]
        public void should_search_for_three_digit_chapter_number_for_anime(int chapterNumber, string expected)
        {
            var criteria = new SequentialChapterSearchCriteria
            {
                Series = _series,
                SceneTitles = new List<string> { "Series Title" },
                VolumeNumber = 1,
                ChapterNumber = chapterNumber,
                AbsoluteChapterNumber = chapterNumber,
                Chapters = new List<Chapter> { new Chapter { VolumeNumber = 1, ChapterNumber = chapterNumber } }
            };

            var results = Subject.GetSearchRequests(criteria);

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0)[0].Should().Contain($@"""Name"":""{expected}""");
        }
    }
}
