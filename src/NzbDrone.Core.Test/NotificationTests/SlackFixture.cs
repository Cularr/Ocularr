using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Slack;
using NzbDrone.Core.Notifications.Slack.Payloads;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class SlackFixture : CoreTest<Slack>
    {
        [Test]
        public void should_name_volume_and_chapters_in_delete_title()
        {
            SlackPayload payload = null;

            Mocker.GetMock<ISlackProxy>()
                  .Setup(s => s.SendPayload(It.IsAny<SlackPayload>(), It.IsAny<SlackSettings>()))
                  .Callback<SlackPayload, SlackSettings>((p, _) => payload = p);

            Subject.Definition = new NotificationDefinition { Settings = new SlackSettings() };

            var works = new List<Work>
            {
                new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 5, Title = "Dog" },
                new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 6, Title = "Chainsaw" }
            };

            Subject.OnWorkFileDelete(new ChapterDeleteMessage
            {
                Series = new Series { Title = "Series Title" },
                WorkFile = new WorkFile { Works = works }
            });

            payload.Attachments[0].Title.Should().Be("Series Title - Vol 1 Ch 5 + Ch 6 - Dog + Chainsaw");
        }

        [Test]
        public void should_show_volume_range_in_title_of_multi_volume_file()
        {
            SlackPayload payload = null;

            Mocker.GetMock<ISlackProxy>()
                  .Setup(s => s.SendPayload(It.IsAny<SlackPayload>(), It.IsAny<SlackSettings>()))
                  .Callback<SlackPayload, SlackSettings>((p, _) => payload = p);

            Subject.Definition = new NotificationDefinition { Settings = new SlackSettings() };

            var works = new List<Work>
            {
                new Work { Kind = WorkKind.Volume, VolumeNumber = 1, Number = 1, Title = "Dog" },
                new Work { Kind = WorkKind.Volume, VolumeNumber = 2, Number = 2, Title = "Chainsaw" }
            };

            Subject.OnWorkFileDelete(new ChapterDeleteMessage
            {
                Series = new Series { Title = "Series Title" },
                WorkFile = new WorkFile { Works = works }
            });

            payload.Attachments[0].Title.Should().Be("Series Title - Volumes 1-2");
        }

        [Test]
        public void should_name_work_without_number_by_series_in_delete_title()
        {
            SlackPayload payload = null;

            Mocker.GetMock<ISlackProxy>()
                  .Setup(s => s.SendPayload(It.IsAny<SlackPayload>(), It.IsAny<SlackSettings>()))
                  .Callback<SlackPayload, SlackSettings>((p, _) => payload = p);

            Subject.Definition = new NotificationDefinition { Settings = new SlackSettings() };

            Subject.OnWorkFileDelete(new ChapterDeleteMessage
            {
                Series = new Series { Title = "Series Title" },
                WorkFile = new WorkFile { Works = new List<Work> { new Work { Kind = WorkKind.Volume, Title = "Chapter Title" } } }
            });

            payload.Attachments[0].Title.Should().Be("Series Title - Chapter Title");
        }
    }
}
