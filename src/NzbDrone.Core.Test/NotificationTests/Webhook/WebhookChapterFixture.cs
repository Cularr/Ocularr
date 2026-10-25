using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Notifications.Webhook;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.NotificationTests.Webhook
{
    [TestFixture]
    public class WebhookChapterFixture : CoreTest
    {
        [Test]
        public void should_include_number_label()
        {
            var chapter = new WebhookChapter(new Work { NumberLabel = "Alpha" });

            chapter.NumberLabel.Should().Be("Alpha");
            chapter.ChapterNumber.Should().BeNull();
        }
    }
}
