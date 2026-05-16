using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkCleanupServiceFixture : DbTest<WorkCleanupService, Work>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());
        }

        private void GivenGraph(int seriesId)
        {
            var parent = Db.Insert(new Work { SeriesId = seriesId, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Volume });
            var child = Db.Insert(new Work { SeriesId = seriesId, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter });
            var collection = Db.Insert(new WorkCollection { SeriesId = seriesId, Kind = WorkKind.Volume });

            Db.Insert(new WorkBinding { SeriesId = seriesId, ParentWorkId = parent.Id, ChildWorkId = child.Id });
            Db.Insert(new WorkCollectionMember { SeriesId = seriesId, CollectionId = collection.Id, WorkId = parent.Id, Position = 1 });
        }

        [Test]
        public void should_delete_graph_of_deleted_series_only()
        {
            GivenGraph(1);
            GivenGraph(2);

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { new Series { Id = 1 } }, false, false));

            Db.All<Work>().Should().OnlyContain(w => w.SeriesId == 2).And.HaveCount(2);
            Db.All<WorkBinding>().Should().OnlyContain(b => b.SeriesId == 2).And.HaveCount(1);
            Db.All<WorkCollection>().Should().OnlyContain(c => c.SeriesId == 2).And.HaveCount(1);
            Db.All<WorkCollectionMember>().Should().OnlyContain(m => m.SeriesId == 2).And.HaveCount(1);
        }
    }
}
