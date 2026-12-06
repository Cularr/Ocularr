using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Discord;
using NzbDrone.Core.Notifications.Discord.Payloads;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class DiscordFixture : CoreTest<Discord>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                  .Returns(new List<ExternalLink>());

            Mocker.SetConstant<INotificationMetadataLinkGenerator>(Mocker.Resolve<NotificationMetadataLinkGenerator>());
        }

        [TestCase(typeof(DiscordGrabFieldType), 8, "Cover")]
        [TestCase(typeof(DiscordImportFieldType), 4, "Format")]
        [TestCase(typeof(DiscordImportFieldType), 8, "Pages")]
        [TestCase(typeof(DiscordImportFieldType), 11, "Cover")]
        [TestCase(typeof(DiscordManualInteractionFieldType), 8, "Cover")]
        public void should_name_comic_fields_without_changing_stored_values(Type fieldType, int value, string name)
        {
            Enum.GetName(fieldType, value).Should().Be(name);
        }

        [Test]
        public void should_name_volume_and_chapters_in_grab_title()
        {
            DiscordPayload payload = null;

            Mocker.GetMock<IDiscordProxy>()
                  .Setup(s => s.SendPayload(It.IsAny<DiscordPayload>(), It.IsAny<DiscordSettings>()))
                  .Callback<DiscordPayload, DiscordSettings>((p, _) => payload = p);

            Subject.Definition = new NotificationDefinition { Settings = new DiscordSettings { GrabFields = new int[0] } };

            var series = new Series { Title = "Series Title" };
            var works = new List<Work>
            {
                new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 5, Title = "Chapter Title" },
                new Work { Kind = WorkKind.Chapter, NumberLabel = "Alpha", Title = "Other Chapter Title" }
            };

            Subject.OnGrab(new GrabMessage
            {
                Series = series,
                Quality = new QualityModel(Quality.Unknown),
                Chapter = new RemoteWork { Series = series, Works = works, ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.Unknown) } }
            });

            payload.Embeds[0].Title.Should().Be("Series Title - Vol 1 Ch 5 + Ch Alpha - Chapter Title + Other Chapter Title");
        }

        [Test]
        public void should_show_volume_range_in_grab_title_of_multi_volume_pack()
        {
            DiscordPayload payload = null;

            Mocker.GetMock<IDiscordProxy>()
                  .Setup(s => s.SendPayload(It.IsAny<DiscordPayload>(), It.IsAny<DiscordSettings>()))
                  .Callback<DiscordPayload, DiscordSettings>((p, _) => payload = p);

            Subject.Definition = new NotificationDefinition { Settings = new DiscordSettings { GrabFields = new int[0] } };

            var series = new Series { Title = "Series Title" };
            var works = new List<Work>
            {
                new Work { Kind = WorkKind.Volume, VolumeNumber = 1, Number = 1, Title = "Volume Title" },
                new Work { Kind = WorkKind.Volume, VolumeNumber = 3, Number = 3, Title = "Other Volume Title" }
            };

            Subject.OnGrab(new GrabMessage
            {
                Series = series,
                Quality = new QualityModel(Quality.Unknown),
                Chapter = new RemoteWork { Series = series, Works = works, ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.Unknown) } }
            });

            payload.Embeds[0].Title.Should().Be("Series Title - Volumes 1, 3");
        }

        [Test]
        public void should_name_work_without_number_by_series_in_grab_title()
        {
            DiscordPayload payload = null;

            Mocker.GetMock<IDiscordProxy>()
                  .Setup(s => s.SendPayload(It.IsAny<DiscordPayload>(), It.IsAny<DiscordSettings>()))
                  .Callback<DiscordPayload, DiscordSettings>((p, _) => payload = p);

            Subject.Definition = new NotificationDefinition { Settings = new DiscordSettings { GrabFields = new int[0] } };

            var series = new Series { Title = "Series Title" };
            var works = new List<Work> { new Work { Kind = WorkKind.Volume, Title = "Volume Title" } };

            Subject.OnGrab(new GrabMessage
            {
                Series = series,
                Quality = new QualityModel(Quality.Unknown),
                Chapter = new RemoteWork { Series = series, Works = works, ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.Unknown) } }
            });

            payload.Embeds[0].Title.Should().Be("Series Title - Volume Title");
        }
    }
}
