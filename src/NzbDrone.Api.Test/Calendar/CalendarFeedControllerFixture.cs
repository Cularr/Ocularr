using System;
using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Calendar;

namespace NzbDrone.Api.Test.Calendar
{
    [TestFixture]
    public class CalendarFeedControllerFixture : TestBase<CalendarFeedController>
    {
        private NzbDrone.Core.Comic.Series _series;

        [SetUp]
        public void Setup()
        {
            _series = new NzbDrone.Core.Comic.Series { Id = 1, Title = "Chainsaw Man", Tags = new HashSet<int>(), Publishers = new List<NzbDrone.Core.Comic.SeriesPublisher>() };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<NzbDrone.Core.Comic.Series> { _series });
        }

        private string Feed(Work work)
        {
            work.SeriesId = 1;
            work.ReleaseDateUtc = DateTime.UtcNow;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .Returns(new List<Work> { work });

            return Subject.GetCalendarFeed().Result.Should().BeOfType<ContentHttpResult>().Subject.ResponseContent;
        }

        [Test]
        public void should_name_chapter_with_volume()
        {
            Feed(new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 5, Title = "Dog" })
                .Should().Contain("SUMMARY:Chainsaw Man - Vol 1 Ch 5 - Dog");
        }

        [Test]
        public void should_name_chapter_without_volume()
        {
            Feed(new Work { Kind = WorkKind.Chapter, Number = 10.5m, Title = "Dog" })
                .Should().Contain("SUMMARY:Chainsaw Man - Ch 10.5 - Dog");
        }

        [Test]
        public void should_name_label_only_chapter()
        {
            Feed(new Work { Kind = WorkKind.Chapter, NumberLabel = "Alpha", Title = "Dog" })
                .Should().Contain("SUMMARY:Chainsaw Man - Ch Alpha - Dog");
        }

        [Test]
        public void should_name_volume_without_title()
        {
            Feed(new Work { Kind = WorkKind.Volume, VolumeNumber = 3, Number = 3 })
                .Should().Contain("SUMMARY:Chainsaw Man - Vol 3\r\n");
        }

        [Test]
        public void should_keep_chronological_summary()
        {
            _series.Ordering = Order.Chronological;

            Feed(new Work { Kind = WorkKind.Chapter, Number = 5, Title = "Strip" })
                .Should().Contain("SUMMARY:Chainsaw Man - Strip");
        }

        [Test]
        public void should_count_renumbered_first_issue_as_first_chapter()
        {
            var work = new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 2, NumberLabel = "1", Title = "Dog", SeriesId = 1, ReleaseDateUtc = DateTime.UtcNow };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .Returns(new List<Work> { work });

            Subject.GetCalendarFeed(firstChaptersOnly: true).Result.Should().BeOfType<ContentHttpResult>().Subject.ResponseContent
                .Should().Contain("SUMMARY:Chainsaw Man - Vol 1 Ch 1 - Dog");
        }
    }
}
