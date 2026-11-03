using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.FileList;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.FileListTests
{
    public class FileListRequestGeneratorFixture : CoreTest<FileListRequestGenerator>
    {
        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new FileListSettings { Username = "someuser", Passkey = "somepass" };
        }

        private List<string> GetUrls(IndexerPageableRequestChain chain)
        {
            return chain.GetAllTiers().SelectMany(t => t).Select(r => r.Url.FullUri).ToList();
        }

        [Test]
        public void should_default_to_books_category()
        {
            new FileListSettings().Categories.Should().Equal(29);
        }

        [Test]
        public void should_search_chapter_by_query_text()
        {
            var criteria = new SingleChapterSearchCriteria { SceneTitles = ["Berserk"], VolumeNumber = 5, ChapterNumber = 42 };

            var urls = GetUrls(Subject.GetSearchRequests(criteria));

            urls.Should().ContainSingle().Which.Should().Contain("category=29").And.Contain("query=Berserk%2042");
            urls.Should().NotContain(u => u.Contains("volume=") || u.Contains("chapter="));
        }

        [Test]
        public void should_search_issue_zero()
        {
            var criteria = new SingleChapterSearchCriteria { SceneTitles = ["Batman"], VolumeNumber = 0, ChapterNumber = 0 };

            var urls = GetUrls(Subject.GetSearchRequests(criteria));

            urls.Should().HaveCount(2);
            urls[0].Should().EndWith("query=Batman%200");
            urls[1].Should().EndWith("query=Batman%2000");
        }

        [Test]
        public void should_search_volume_by_query_text()
        {
            var criteria = new VolumeSearchCriteria { SceneTitles = ["Berserk"], VolumeNumber = 5 };

            var urls = GetUrls(Subject.GetSearchRequests(criteria));

            urls.Should().HaveCount(2);
            urls[0].Should().Contain("query=Berserk%20v05");
            urls[1].Should().Contain("query=Berserk%20vol%2005");
            urls.Should().NotContain(u => u.Contains("volume="));
        }

        [Test]
        public void should_search_sequential_chapter_in_categories()
        {
            var criteria = new SequentialChapterSearchCriteria { SceneTitles = ["Berserk"], VolumeNumber = 1, ChapterNumber = 3 };

            var urls = GetUrls(Subject.GetSearchRequests(criteria));

            urls.Should().HaveCount(2);
            urls.Should().OnlyContain(u => u.Contains("category=29") && !u.Contains("chapter="));
            urls[0].Should().Contain("query=Berserk%203");
            urls[1].Should().Contain("query=Berserk%2003");
        }
    }
}
