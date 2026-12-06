using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Telegram;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationMetadataLinkGeneratorFixture : CoreTest<NotificationMetadataLinkGenerator>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1 };

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new() { Name = "AniList", Url = "https://anilist.co/manga/30013" },
                      new() { Name = "Kitsu", Url = "https://kitsu.io/manga/38" },
                      new() { Name = "MangaBaka", Url = "https://mangabaka.org/manga/377/SERIES-TITLE" },
                      new() { Name = "MyAnimeList", Url = "https://myanimelist.net/manga/13" },
                      new() { Name = "MangaUpdates", Url = null }
                  });
        }

        [Test]
        public void should_select_requested_links_in_requested_order()
        {
            var result = Subject.GenerateLinks(_series, new[] { (int)MetadataLinkType.MyAnimeList, (int)MetadataLinkType.MangaBaka });

            result.Select(l => l.Label).Should().Equal("MyAnimeList", "MangaBaka");
            result.Select(l => l.Type).Should().Equal(MetadataLinkType.MyAnimeList, MetadataLinkType.MangaBaka);
        }

        [Test]
        public void should_skip_unselected_and_empty_links()
        {
            var result = Subject.GenerateLinks(_series, new[] { (int)MetadataLinkType.MangaUpdates, (int)MetadataLinkType.AniList });

            result.Should().ContainSingle(l => l.Label == "AniList" && l.Link == "https://anilist.co/manga/30013");
        }

        [Test]
        public void should_return_no_links_without_series()
        {
            Subject.GenerateLinks(null, new[] { (int)MetadataLinkType.AniList }).Should().BeEmpty();
        }

        [Test]
        public void should_preview_selected_telegram_link()
        {
            var links = Subject.GenerateLinks(_series, new[] { (int)MetadataLinkType.MangaBaka, (int)MetadataLinkType.AniList });
            var options = new TelegramLinkPreviewOptions(links, new TelegramSettings { LinkPreview = (int)MetadataLinkPreviewType.AniList });

            options.IsDisabled.Should().BeFalse();
            options.Url.Should().Be("https://anilist.co/manga/30013");
        }

        [Test]
        public void should_not_disable_telegram_preview_without_matching_link()
        {
            var options = new TelegramLinkPreviewOptions(new List<NotificationMetadataLink>(), new TelegramSettings { LinkPreview = (int)MetadataLinkPreviewType.MangaBaka });

            options.IsDisabled.Should().BeFalse();
            options.Url.Should().BeNull();
        }

        [Test]
        public void should_disable_telegram_preview_when_none()
        {
            var links = Subject.GenerateLinks(_series, new[] { (int)MetadataLinkType.AniList });
            var options = new TelegramLinkPreviewOptions(links, new TelegramSettings { LinkPreview = (int)MetadataLinkPreviewType.None });

            options.IsDisabled.Should().BeTrue();
        }
    }
}
