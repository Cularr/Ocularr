using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Telegram;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.Telegram
{
    [TestFixture]
    public class TelegramFixture : CoreTest<Notifications.Telegram.Telegram>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<INotificationMetadataLinkGenerator>(Mocker.Resolve<NotificationMetadataLinkGenerator>());
            Subject.Definition = new NotificationDefinition { Settings = new TelegramSettings { MetadataLinks = new[] { (int)MetadataLinkType.AniList } } };
        }

        [Test]
        public void should_send_manual_interaction_without_links_when_series_is_unknown()
        {
            Subject.OnManualInteractionRequired(new ManualInteractionRequiredMessage { Message = "Unknown" });

            Mocker.GetMock<ITelegramProxy>()
                  .Verify(v => v.SendNotification(It.IsAny<string>(), "Unknown", It.Is<List<NotificationMetadataLink>>(l => l.Count == 0), It.IsAny<TelegramSettings>()), Times.Once());
        }
    }
}
