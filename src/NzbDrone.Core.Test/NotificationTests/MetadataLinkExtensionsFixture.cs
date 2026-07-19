using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Telegram;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class MetadataLinkExtensionsFixture : CoreTest
    {
        private List<ExternalLink> _links;

        [SetUp]
        public void Setup()
        {
            _links = new List<ExternalLink>
            {
                new() { Name = "AniList", Url = "https://anilist.co/manga/30013" },
                new() { Name = "Kitsu", Url = "https://kitsu.io/manga/38" },
                new() { Name = "MangaBaka", Url = "https://mangabaka.org/manga/377/ONE-PIECE" },
                new() { Name = "MyAnimeList", Url = "https://myanimelist.net/manga/13" },
                new() { Name = "MangaUpdates", Url = null }
            };
        }

        [Test]
        public void should_select_requested_links_in_requested_order()
        {
            var result = _links.SelectMetadataLinks(new[] { (int)MetadataLinkType.MyAnimeList, (int)MetadataLinkType.MangaBaka });

            result.Should().HaveCount(2);
            result[0].Name.Should().Be("MyAnimeList");
            result[1].Name.Should().Be("MangaBaka");
        }

        [Test]
        public void should_skip_unselected_and_empty_links()
        {
            var result = _links.SelectMetadataLinks(new[] { (int)MetadataLinkType.MangaUpdates, (int)MetadataLinkType.AniList });

            result.Should().ContainSingle(l => l.Name == "AniList");
        }

        [Test]
        public void should_find_preferred_link()
        {
            _links.FindMetadataLink((int)MetadataLinkType.MangaBaka).Url.Should().Be("https://mangabaka.org/manga/377/ONE-PIECE");
        }

        [Test]
        public void should_preview_selected_telegram_link()
        {
            var options = new TelegramLinkPreviewOptions(_links, new TelegramSettings { LinkPreview = (int)MetadataLinkPreviewType.AniList });

            options.IsDisabled.Should().BeFalse();
            options.Url.Should().Be("https://anilist.co/manga/30013");
        }

        [Test]
        public void should_disable_telegram_preview_without_matching_link()
        {
            var options = new TelegramLinkPreviewOptions(new List<ExternalLink>(), new TelegramSettings { LinkPreview = (int)MetadataLinkPreviewType.MangaBaka });

            options.IsDisabled.Should().BeTrue();
            options.Url.Should().BeNull();
        }

        [Test]
        public void should_disable_telegram_preview_when_none()
        {
            var options = new TelegramLinkPreviewOptions(_links, new TelegramSettings { LinkPreview = (int)MetadataLinkPreviewType.None });

            options.IsDisabled.Should().BeTrue();
        }
    }
}
