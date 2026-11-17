using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedWorksFixture : DbTest<CleanupOrphanedWorks, Work>
    {
        [Test]
        public void should_delete_orphaned_works()
        {
            var work = Builder<Work>.CreateNew()
                                    .BuildNew();

            Db.Insert(work);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_works()
        {
            var series = Builder<Series>.CreateNew()
                                        .BuildNew();

            Db.Insert(series);

            var works = Builder<Work>.CreateListOfSize(2)
                                     .TheFirst(1)
                                     .With(e => e.SeriesId = series.Id)
                                     .BuildListOfNew();

            Db.InsertMany(works);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.SeriesId == series.Id);
        }

        [Test]
        public void should_delete_links_without_work()
        {
            var series = Builder<Series>.CreateNew()
                                        .BuildNew();

            Db.Insert(series);

            var work = Builder<Work>.CreateNew()
                                    .With(e => e.SeriesId = series.Id)
                                    .BuildNew();

            Db.Insert(work);
            Db.Insert(new WorkLink { SeriesId = series.Id, WorkId = work.Id + 100 });

            Subject.Clean();

            Db.All<WorkLink>().Select(l => l.WorkId).Should().Equal(work.Id);
        }
    }
}
