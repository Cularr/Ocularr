using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications.LANraragi;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.LANraragi
{
    [TestFixture]
    public class LANraragiTagsFixture : CoreTest
    {
        private ComicTag _tag;

        [SetUp]
        public void Setup()
        {
            _tag = new ComicTag
            {
                Series = "Series Title",
                Title = "Series Title Vol. 1",
                Writer = "Willow Harbor",
                Penciller = "Meadow Pine",
                Publisher = "Glacier",
                LanguageISO = "ja",
                Genre = "Adventure, Drama, Fantasy",
                Characters = "Warm, Hollis",
                Links = new List<string> { "https://mangabaka.dev/1234" }
            };
        }

        [Test]
        public void should_build_tags_like_the_comicinfo_plugin()
        {
            LANraragiTags.Merge(null, _tag).Should().Be("series:Series Title, group:Willow Harbor, artist:Meadow Pine, source:https://mangabaka.dev/1234, character:Warm, character:Hollis, publisher:Glacier, language:ja, Adventure, Drama, Fantasy");
        }

        [Test]
        public void should_keep_user_tags_and_replace_owned_namespaces()
        {
            var existing = "series:Alternate Title, group:wrong writer, artist:wrong artist, date_added:1553537258, favourite, rating:5";

            LANraragiTags.Merge(existing, _tag).Should().Be("series:Series Title, group:Willow Harbor, artist:Meadow Pine, source:https://mangabaka.dev/1234, character:Warm, character:Hollis, publisher:Glacier, language:ja, Adventure, Drama, Fantasy, date_added:1553537258, favourite, rating:5");
        }

        [Test]
        public void should_not_repeat_plain_tags()
        {
            LANraragiTags.Merge("fantasy, date_added:1553537258", _tag).Should().Be("series:Series Title, group:Willow Harbor, artist:Meadow Pine, source:https://mangabaka.dev/1234, character:Warm, character:Hollis, publisher:Glacier, language:ja, Adventure, Drama, Fantasy, date_added:1553537258");
        }

        [Test]
        public void should_add_comic_tags_as_plain_tags()
        {
            var tag = new ComicTag { Series = "Other Series", Genre = "Action", Tags = "Aliens, Yokai" };

            LANraragiTags.Merge(string.Empty, tag).Should().Be("series:Other Series, Action, Aliens, Yokai");
        }
    }
}
