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
                SceneTitles = new List<string>() { "Naruto Shippuuden" },
                VolumeNumber = 1,
            };

            _sequentialSearchCriteria = new SequentialChapterSearchCriteria()
            {
                SceneTitles = new List<string>() { "Naruto Shippuuden" },
                AbsoluteChapterNumber = 9,
                VolumeNumber = 1,
                ChapterNumber = 9
            };

            _sequentialVolumeSearchCriteria = new SequentialVolumeSearchCriteria()
            {
                SceneTitles = new List<string>() { "Naruto Shippuuden" },
                VolumeNumber = 3
            };
        }

        [Test]
        public void should_not_search_volume()
        {
            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.GetAllTiers().Should().HaveCount(0);
        }

        [Test]
        public void should_search_volume()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_volumeSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("term=Naruto+Shippuuden+s01");
        }

        [Test]
        public void should_use_only_absolute_numbering_for_sequential_search()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetTier(0).Should().HaveCount(2);
            var pages = results.GetTier(0).Take(2).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("term=Naruto+Shippuuden+9");
            pages[1].Url.FullUri.Should().Contain("term=Naruto+Shippuuden+09");
        }

        [Test]
        public void should_also_use_standard_numbering_for_sequential_search()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetTier(0).Should().HaveCount(3);
            var pages = results.GetTier(0).Take(3).Select(t => t.First()).ToList();

            pages[0].Url.FullUri.Should().Contain("term=Naruto+Shippuuden+9");
            pages[1].Url.FullUri.Should().Contain("term=Naruto+Shippuuden+09");
            pages[2].Url.FullUri.Should().Contain("term=Naruto+Shippuuden+s01e09");
        }

        [Test]
        public void should_search_by_standard_volume_number()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("term=Naruto+Shippuuden+s03");
        }

        [Test]
        public void should_search_volume_title_alias_without_the_volume_number()
        {
            Subject.Settings.SequentialFormatSearch = true;
            _sequentialVolumeSearchCriteria.VolumeSceneTitles = new List<string> { "Naruto Shippuuden" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetTier(0).Should().HaveCount(1);
            results.GetTier(0).First().First().Url.FullUri.Should().Contain("term=Naruto+Shippuuden");
            results.GetTier(0).First().First().Url.FullUri.Should().NotContain("s03");
        }

        [Test]
        public void should_search_volume_title_alias_when_standard_format_search_is_disabled()
        {
            Subject.Settings.SequentialFormatSearch = false;
            _sequentialVolumeSearchCriteria.VolumeSceneTitles = new List<string> { "Naruto Shippuuden" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetTier(0).Should().HaveCount(1);
            results.GetTier(0).First().First().Url.FullUri.Should().Contain("term=Naruto+Shippuuden");
            results.GetTier(0).First().First().Url.FullUri.Should().NotContain("s03");
        }

        [Test]
        public void should_only_search_the_volume_title_without_the_volume_number()
        {
            Subject.Settings.SequentialFormatSearch = true;
            _sequentialVolumeSearchCriteria.SceneTitles = new List<string> { "Naruto", "Naruto Shippuuden" };
            _sequentialVolumeSearchCriteria.VolumeSceneTitles = new List<string> { "Naruto Shippuuden" };

            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            var pages = results.GetTier(0).Select(t => t.First().Url.FullUri).ToList();

            pages.Should().HaveCount(2);
            pages.Should().Contain(p => p.Contains("term=Naruto+s03"));
            pages.Should().Contain(p => p.Contains("term=Naruto+Shippuuden") && !p.Contains("s03"));
        }
    }
}
