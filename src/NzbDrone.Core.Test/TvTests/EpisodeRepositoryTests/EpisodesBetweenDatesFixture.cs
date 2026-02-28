using System;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterRepositoryTests
{
    [TestFixture]
    public class ChaptersBetweenDatesFixture : DbTest<ChapterRepository, Chapter>
    {
        [SetUp]
        public void Setup()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.PagesPerChapter = 30)
                                        .With(s => s.Monitored = true)
                                        .Build();

            series.Id = Db.Insert(series).Id;

            var chapter = Builder<Chapter>.CreateNew()
                                          .With(e => e.Id = 0)
                                          .With(e => e.SeriesId = series.Id)
                                          .With(e => e.Monitored = true)
                                          .Build();

            Db.Insert(chapter);
        }

        [Test]
        public void should_get_chapters()
        {
            var chapters = Subject.ChaptersBetweenDates(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(3), false, true);
            chapters.Should().HaveCount(1);
        }
    }
}
