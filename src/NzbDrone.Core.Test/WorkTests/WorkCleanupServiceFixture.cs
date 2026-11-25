using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.MediaFiles;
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
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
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

        [Test]
        public void should_keep_works_shared_with_another_series()
        {
            var shared = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter, Monitored = true });
            Mocker.Resolve<IWorkRepository>().InsertLinks(new[] { new Work { Id = shared.Id, SeriesId = 2 } });

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { new Series { Id = 2 } }, false, false));

            Mocker.Resolve<IWorkRepository>().GetBySeriesId(1).Should().ContainSingle(w => w.Id == shared.Id && w.Monitored);
            Db.All<WorkLink>().Should().ContainSingle(l => l.SeriesId == 1);
        }

        [Test]
        public void should_recalculate_series_that_shared_works_with_deleted_series()
        {
            var shared = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter });
            Mocker.Resolve<IWorkRepository>().InsertLinks(new[] { new Work { Id = shared.Id, SeriesId = 2 } });
            GivenGraph(3);

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { new Series { Id = 2 } }, false, false));

            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(1, It.Is<IEnumerable<int>>(ids => ids.Empty())), Times.Once());
            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_sync_tags_of_works_shared_with_deleted_series()
        {
            var shared = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter });
            Mocker.Resolve<IWorkRepository>().InsertLinks(new[] { new Work { Id = shared.Id, SeriesId = 2 } });
            GivenGraph(2);

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { new Series { Id = 2 } }, false, false));

            Mocker.GetMock<IComicTagService>().Verify(v => v.SyncTags(It.Is<List<Work>>(l => l.Single().Id == shared.Id)), Times.Once());
        }

        [Test]
        public void should_pick_titles_of_works_shared_with_deleted_series()
        {
            var shared = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter });
            Mocker.Resolve<IWorkRepository>().InsertLinks(new[] { new Work { Id = shared.Id, SeriesId = 2 } });

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { new Series { Id = 1 } }, false, false));

            Mocker.GetMock<IWorkTitleService>().Verify(v => v.UpdateTitles(It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { shared.Id }))), Times.Once());
        }
    }
}
