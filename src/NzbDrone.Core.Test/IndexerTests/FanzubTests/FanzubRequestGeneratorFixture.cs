using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Fanzub;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.FanzubTests
{
    public class FanzubRequestGeneratorFixture : CoreTest<FanzubRequestGenerator>
    {
        private VolumeSearchCriteria _volumeSearchCriteria;
        private SequentialChapterSearchCriteria _sequentialSearchCriteria;
        private SequentialVolumeSearchCriteria _sequentialVolumeSearchCriteria;

        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new FanzubSettings()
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
                VolumeNumber = 3,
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

            page.Url.FullUri.Should().Contain("q=\"Naruto+Shippuuden%20S01\"|\"Naruto+Shippuuden%20-%20S01\"");
        }

        [Test]
        public void should_use_only_absolute_numbering_for_sequential_search()
        {
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("q=\"Naruto+Shippuuden%2009\"|\"Naruto+Shippuuden%20-%2009\"");
        }

        [Test]
        public void should_also_use_standard_numbering_for_sequential_search()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("q=\"Naruto+Shippuuden%2009\"|\"Naruto+Shippuuden%20-%2009\"|\"Naruto+Shippuuden%20S01E09\"|\"Naruto+Shippuuden%20-%20S01E09\"");
        }

        [Test]
        public void should_search_by_standard_volume_number()
        {
            Subject.Settings.SequentialFormatSearch = true;
            var results = Subject.GetSearchRequests(_sequentialVolumeSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("q=\"Naruto+Shippuuden%20S03\"|\"Naruto+Shippuuden%20-%20S03\"");
        }
    }
}
