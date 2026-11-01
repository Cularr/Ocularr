using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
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
    public class CalendarControllerSharedFixture : TestBase<CalendarController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<NzbDrone.Core.Comic.Series>
                  {
                      new() { Id = 2, SeriesType = SeriesType.Magazine, Tags = new HashSet<int> { 5 } },
                      new() { Id = 1, SeriesType = SeriesType.Manga, Tags = new HashSet<int>() }
                  });

            Mocker.GetMock<ITagService>()
                  .Setup(s => s.GetTag("5"))
                  .Returns(new Tag { Id = 5 });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .Returns(() => new List<Work>
                  {
                      new() { Id = 7, SeriesId = 2, Kind = WorkKind.Chapter },
                      new() { Id = 7, SeriesId = 1, Kind = WorkKind.Chapter }
                  });
        }

        [Test]
        public void should_return_a_shared_work_once_under_its_series()
        {
            var works = Subject.GetCalendar(null, null).Value;

            works.Should().ContainSingle();
            works.Single().SeriesId.Should().Be(1);
        }

        [Test]
        public void should_keep_a_shared_work_when_only_another_series_has_the_tag()
        {
            var works = Subject.GetCalendar(null, null, tags: "5").Value;

            works.Should().ContainSingle();
            works.Single().SeriesId.Should().Be(2);
        }
    }
}
