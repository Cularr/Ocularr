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
    public class CleanupOrphanedWorkCollectionMembersFixture : DbTest<CleanupOrphanedWorkCollectionMembers, WorkCollectionMember>
    {
        private Series _series;
        private WorkCollection _collection;
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .BuildNew();

            Db.Insert(_series);

            _collection = Builder<WorkCollection>.CreateNew()
                                                 .With(e => e.SeriesId = _series.Id)
                                                 .BuildNew();

            Db.Insert(_collection);

            _work = Builder<Work>.CreateNew()
                                 .With(e => e.SeriesId = _series.Id)
                                 .BuildNew();

            Db.Insert(_work);
        }

        [Test]
        public void should_delete_orphaned_work_collection_members()
        {
            Db.Insert(new WorkCollectionMember { SeriesId = _series.Id + 100, CollectionId = _collection.Id, WorkId = _work.Id });
            Db.Insert(new WorkCollectionMember { SeriesId = _series.Id, CollectionId = _collection.Id + 100, WorkId = _work.Id });
            Db.Insert(new WorkCollectionMember { SeriesId = _series.Id, CollectionId = _collection.Id, WorkId = _work.Id + 100 });

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_work_collection_members()
        {
            Db.Insert(new WorkCollectionMember { SeriesId = _series.Id, CollectionId = _collection.Id, WorkId = _work.Id });

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }
    }
}
