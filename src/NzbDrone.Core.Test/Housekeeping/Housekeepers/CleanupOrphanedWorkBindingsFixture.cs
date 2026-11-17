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
    public class CleanupOrphanedWorkBindingsFixture : DbTest<CleanupOrphanedWorkBindings, WorkBinding>
    {
        private Series _series;
        private Work _parent;
        private Work _child;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .BuildNew();

            Db.Insert(_series);

            var works = Builder<Work>.CreateListOfSize(2)
                                     .All()
                                     .With(e => e.SeriesId = _series.Id)
                                     .BuildListOfNew();

            _parent = Db.Insert(works[0]);
            _child = Db.Insert(works[1]);
        }

        [Test]
        public void should_delete_orphaned_work_bindings()
        {
            Db.Insert(new WorkBinding { SeriesId = _series.Id + 100, ParentWorkId = _parent.Id, ChildWorkId = _child.Id });
            Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = _parent.Id + 100, ChildWorkId = _child.Id });
            Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = _parent.Id, ChildWorkId = _child.Id + 100 });

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_work_bindings()
        {
            Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = _parent.Id, ChildWorkId = _child.Id });

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }
    }
}
