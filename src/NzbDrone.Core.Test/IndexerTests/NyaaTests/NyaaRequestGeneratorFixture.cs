using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Nyaa;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NyaaTests
{
    public class NyaaRequestGeneratorFixture : CoreTest<NyaaRequestGenerator>
    {
        private VolumeSearchCriteria _volumeSearchCriteria;
        private SequentialChapterSearchCriteria _sequentialSearchCriteria;
        private SequentialVolumeSearchCriteria _sequentialVolumeSearchCriteria;

        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new NyaaSettings()
            {
                BaseUrl = "http://127.0.0.1:1234/",
            };

            _volumeSearchCriteria = new VolumeSearchCriteria()
            {
                SceneTitles = new List<string>() { "Other Series" },
                VolumeNumber = 1,
            };

            _sequentialSearchCriteria = new SequentialChapterSearchCriteria()
            {
                SceneTitles = new List<string>() { "Other Series" },
                AbsoluteChapterNumber = 9,
                VolumeNumber = 1,
                ChapterNumber = 9
            };

            _sequentialVolumeSearchCriteria = new SequentialVolumeSearchCriteria()
            {
                SceneTitles = new List<string>() { "Other Series" },
                VolumeNumber = 3
            };
        }

        [Test]
        public void should_default_to_literature_category()
        {
            new NyaaSettings().AdditionalParameters.Should().Contain("c=3_0");
        }

        [Test]
        public void should_search_volume_by_short_and_long_volume_prefix()
        {
            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            var urls = results.GetTier(0).Select(r => r.Single().Url.FullUri).ToList();

            urls.Should().HaveCount(2);
            urls[0].Should().Contain("term=Other+Series+v01");
            urls[1].Should().Contain("term=Other+Series+vol+01");
        }

        [Test]
        public void should_search_chapter_by_number()
        {
            var criteria = new SingleChapterSearchCriteria { SceneTitles = ["Series Title"], VolumeNumber = 0, ChapterNumber = 179 };

            var results = Subject.GetSearchRequests(criteria);

            results.GetAllTiers().SelectMany(t => t).Single().Url.FullUri.Should().Contain("term=Series+Title+179");
        }

        [Test]
        public void should_search_single_chapter_below_ten_with_padded_number()
        {
            var criteria = new SingleChapterSearchCriteria { SceneTitles = ["Series Title"], VolumeNumber = 0, ChapterNumber = 3.5m };

            var urls = Subject.GetSearchRequests(criteria).GetAllTiers().Select(r => r.First().Url.FullUri).ToList();

            urls.Should().Contain(u => u.Contains("term=Series+Title+3.5"));
            urls.Should().Contain(u => u.Contains("term=Series+Title+03.5"));
        }

        [Test]
        public void should_use_only_absolute_numbering_for_sequential_search()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetTier(0).Should().HaveCount(2);
            var pages = results.GetTier(0).Take(2).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("term=Other+Series+9");
            pages[1].Url.FullUri.Should().Contain("term=Other+Series+09");
        }

        [Test]
        public void should_not_offer_episode_format_search()
        {
            typeof(NyaaSettings).GetProperty("SequentialFormatSearch").Should().BeNull();
        }

        [Test]
        public void should_search_by_standard_volume_number()
        {
            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var urls = results.GetTier(0).Select(r => r.Single().Url.FullUri).ToList();

            urls.Should().HaveCount(2);
            urls[0].Should().Contain("term=Other+Series+v03");
            urls[1].Should().Contain("term=Other+Series+vol+03");
        }

        [Test]
        public void should_fall_back_to_title_search_for_volume_packs()
        {
            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.Tiers.Should().Be(2);

            var fallback = results.GetTier(1).Select(r => r.Single().Url.FullUri).ToList();

            fallback.Should().HaveCount(2);
            fallback[0].Should().EndWith("term=Other+Series");
            fallback[1].Should().EndWith("term=Other+Series+1");
        }
    }
}
