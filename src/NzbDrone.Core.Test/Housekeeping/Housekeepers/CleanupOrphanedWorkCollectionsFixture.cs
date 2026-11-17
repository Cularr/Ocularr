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
    public class CleanupOrphanedWorkCollectionsFixture : DbTest<CleanupOrphanedWorkCollections, WorkCollection>
    {
        [Test]
        public void should_delete_orphaned_work_collections()
        {
            var collection = Builder<WorkCollection>.CreateNew()
                                                    .BuildNew();

            Db.Insert(collection);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_work_collections()
        {
            var series = Builder<Series>.CreateNew()
                                        .BuildNew();

            Db.Insert(series);

            var collections = Builder<WorkCollection>.CreateListOfSize(2)
                                                     .TheFirst(1)
                                                     .With(e => e.SeriesId = series.Id)
                                                     .BuildListOfNew();

            Db.InsertMany(collections);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.SeriesId == series.Id);
        }
    }
}
