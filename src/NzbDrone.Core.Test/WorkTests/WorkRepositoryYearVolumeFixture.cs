using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkRepositoryYearVolumeFixture : DbTest<WorkRepository, Work>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());

            _series = Builder<Series>.CreateNew().With(s => s.ForeignSeriesId = Guid.NewGuid()).BuildNew();
            _series.Id = Db.Insert(_series).Id;
        }

        private Work GivenWork(WorkKind kind)
        {
            var work = Builder<Work>.CreateNew()
                                    .With(w => w.Id = 0)
                                    .With(w => w.SeriesId = _series.Id)
                                    .With(w => w.ForeignWorkId = Guid.NewGuid())
                                    .With(w => w.Kind = kind)
                                    .With(w => w.Monitored = false)
                                    .With(w => w.InEdition = kind == WorkKind.Magazine)
                                    .With(w => w.InMonitoredEdition = false)
                                    .With(w => w.ReleaseDateUtc = DateTime.UtcNow.AddDays(1))
                                    .BuildNew();

            return Db.Insert(work);
        }

        [Test]
        public void should_not_list_year_volume_in_calendar_of_all_editions()
        {
            var yearVolume = GivenWork(WorkKind.Volume);
            var issue = GivenWork(WorkKind.Magazine);
            Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = yearVolume.Id, ChildWorkId = issue.Id });

            Subject.WorksBetweenDates(DateTime.UtcNow, DateTime.UtcNow.AddDays(2), true, true, true)
                   .Select(w => w.Id).Should().Equal(issue.Id);
        }
    }
}
