using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Pushcut;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class PushcutFixture : CoreTest<Pushcut>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<INotificationMetadataLinkGenerator>(Mocker.Resolve<NotificationMetadataLinkGenerator>());
        }

        [Test]
        public void should_only_send_links_with_url_as_actions()
        {
            var series = new Series { Id = 1, Title = "Series" };

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new ExternalLink { SeriesId = 1, Name = "OpenTome", ExternalId = "abc-1" },
                      new ExternalLink { SeriesId = 1, Name = "AniList", ExternalId = "1", Url = "https://anilist.co/manga/1" }
                  });

            Subject.Definition = new NotificationDefinition { Settings = new PushcutSettings { MetadataLinks = new[] { (int)MetadataLinkType.AniList } } };

            Subject.OnGrab(new GrabMessage { Series = series, Message = "Grabbed" });

            Mocker.GetMock<IPushcutProxy>()
                  .Verify(v => v.SendNotification(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.Is<List<NotificationMetadataLink>>(l => l.Count == 1 && l[0].Label == "AniList"), It.IsAny<PushcutSettings>()), Times.Once());
        }

        [Test]
        public void should_only_send_selected_metadata_links_in_selected_order()
        {
            var series = new Series { Id = 1, Title = "Series" };

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new ExternalLink { SeriesId = 1, Name = "AniList", ExternalId = "1", Url = "https://anilist.co/manga/1" },
                      new ExternalLink { SeriesId = 1, Name = "MangaUpdates", ExternalId = "2", Url = "https://www.mangaupdates.com/series/2" },
                      new ExternalLink { SeriesId = 1, Name = "MangaBaka", ExternalId = "3", Url = "https://mangabaka.org/3" }
                  });

            Subject.Definition = new NotificationDefinition { Settings = new PushcutSettings { MetadataLinks = new[] { (int)MetadataLinkType.MangaBaka, (int)MetadataLinkType.AniList } } };

            Subject.OnGrab(new GrabMessage { Series = series, Message = "Grabbed" });

            Mocker.GetMock<IPushcutProxy>()
                  .Verify(v => v.SendNotification(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.Is<List<NotificationMetadataLink>>(l => l.Count == 2 && l[0].Label == "MangaBaka" && l[1].Label == "AniList"), It.IsAny<PushcutSettings>()), Times.Once());
        }
    }
}
