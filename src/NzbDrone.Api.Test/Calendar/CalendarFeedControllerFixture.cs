using System;
using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Tags;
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
            _series = new NzbDrone.Core.Comic.Series { Id = 1, Title = "Series Title", Tags = new HashSet<int>(), Publishers = new List<NzbDrone.Core.Comic.SeriesPublisher>() };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindSeries(It.IsAny<IEnumerable<int>>()))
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
            Feed(new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 5, Title = "Chapter Title" })
                .Should().Contain("SUMMARY:Series Title - Vol 1 Ch 5 - Chapter Title");
        }

        [Test]
        public void should_name_chapter_without_volume()
        {
            Feed(new Work { Kind = WorkKind.Chapter, Number = 10.5m, Title = "Chapter Title" })
                .Should().Contain("SUMMARY:Series Title - Ch 10.5 - Chapter Title");
        }

        [Test]
        public void should_name_label_only_chapter()
        {
            Feed(new Work { Kind = WorkKind.Chapter, NumberLabel = "Alpha", Title = "Chapter Title" })
                .Should().Contain("SUMMARY:Series Title - Ch Alpha - Chapter Title");
        }

        [Test]
        public void should_name_volume_without_title()
        {
            Feed(new Work { Kind = WorkKind.Volume, VolumeNumber = 3, Number = 3 })
                .Should().Contain("SUMMARY:Series Title - Vol 3\r\n");
        }

        [Test]
        public void should_keep_chronological_summary()
        {
            _series.Ordering = Order.Chronological;

            Feed(new Work { Kind = WorkKind.Chapter, Number = 5, Title = "Chapter Title" })
                .Should().Contain("SUMMARY:Series Title - Chapter Title");
        }

        [Test]
        public void should_count_renumbered_first_issue_as_first_chapter()
        {
            var work = new Work { Kind = WorkKind.Chapter, VolumeNumber = 1, Number = 2, NumberLabel = "1", Title = "Chapter Title", SeriesId = 1, ReleaseDateUtc = DateTime.UtcNow };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .Returns(new List<Work> { work });

            Subject.GetCalendarFeed(firstChaptersOnly: true).Result.Should().BeOfType<ContentHttpResult>().Subject.ResponseContent
                .Should().Contain("SUMMARY:Series Title - Vol 1 Ch 1 - Chapter Title");
        }

        private string SharedFeed(string tags)
        {
            var magazine = new NzbDrone.Core.Comic.Series { Id = 2, Title = "Weekly Series Title Magazine", SeriesType = SeriesType.Magazine, Tags = new HashSet<int> { 5 }, Publishers = new List<NzbDrone.Core.Comic.SeriesPublisher>() };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<NzbDrone.Core.Comic.Series> { magazine, _series });

            Mocker.GetMock<ITagService>()
                  .Setup(s => s.GetTag("5"))
                  .Returns(new Tag { Id = 5 });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .Returns(new List<Work>
                  {
                      new() { Id = 7, SeriesId = 2, Kind = WorkKind.Chapter, Number = 823, Title = "Chapter Title", ReleaseDateUtc = DateTime.UtcNow },
                      new() { Id = 7, SeriesId = 1, Kind = WorkKind.Chapter, Number = 823, Title = "Chapter Title", ReleaseDateUtc = DateTime.UtcNow }
                  });

            return Subject.GetCalendarFeed(tags: tags).Result.Should().BeOfType<ContentHttpResult>().Subject.ResponseContent;
        }

        [Test]
        public void should_list_a_shared_work_once_under_its_series()
        {
            var feed = SharedFeed("");

            feed.Split("UID:NzbDrone_chapter_7").Should().HaveCount(2);
            feed.Should().Contain("SUMMARY:Series Title - Ch 823 - Chapter Title");
        }

        [Test]
        public void should_keep_a_shared_work_when_only_another_series_has_the_tag()
        {
            SharedFeed("5").Should().Contain("SUMMARY:Weekly Series Title Magazine");
        }

        [TestCase("Volume Title", "SUMMARY:Series Title - Volume Title\r\n")]
        [TestCase(null, "SUMMARY:Series Title\r\n")]
        public void should_name_work_without_number_by_series(string title, string expected)
        {
            Feed(new Work { Kind = WorkKind.Volume, Title = title })
                .Should().Contain(expected);
        }
    }
}
