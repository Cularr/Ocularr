using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkMergeRepositoryFixture : DbTest<WorkMergeRepository, Work>
    {
        private Work _from;
        private Work _to;

        [SetUp]
        public void Setup()
        {
            _to = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter, Monitored = true });
            _from = Db.Insert(new Work { SeriesId = 2, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter, Monitored = false });
        }

        [Test]
        public void should_move_links_and_file_links_onto_the_kept_work()
        {
            Db.Insert(new WorkFileWork { WorkFileId = 5, WorkId = _from.Id });

            Subject.Merge(_from.Id, _to.Id);

            Db.All<Work>().Select(w => w.Id).Should().Equal(_to.Id);
            Db.All<WorkLink>().Select(l => (l.SeriesId, l.WorkId, l.Monitored)).Should().BeEquivalentTo(new[] { (1, _to.Id, true), (2, _to.Id, false) });
            Db.All<WorkFileWork>().Should().ContainSingle(l => l.WorkFileId == 5 && l.WorkId == _to.Id);
        }

        [Test]
        public void should_keep_the_same_binding_in_each_series()
        {
            var parent1 = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Magazine });
            var parent2 = Db.Insert(new Work { SeriesId = 2, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Magazine });
            Db.Insert(new WorkBinding { SeriesId = 1, ParentWorkId = parent1.Id, ChildWorkId = _to.Id });
            Db.Insert(new WorkBinding { SeriesId = 2, ParentWorkId = parent2.Id, ChildWorkId = _from.Id });
            Db.Insert(new WorkBinding { SeriesId = 2, ParentWorkId = parent1.Id, ChildWorkId = _from.Id });

            Subject.Merge(_from.Id, _to.Id);

            Db.All<WorkBinding>().Select(b => (b.SeriesId, b.ParentWorkId, b.ChildWorkId))
              .Should().BeEquivalentTo(new[] { (1, parent1.Id, _to.Id), (2, parent2.Id, _to.Id), (2, parent1.Id, _to.Id) });
        }

        [Test]
        public void should_point_blocklisted_releases_to_the_kept_work()
        {
            Db.Insert(new Blocklist
            {
                SeriesId = 2,
                WorkIds = new List<int> { _from.Id, _to.Id },
                SourceTitle = "WSTM",
                Quality = new QualityModel(Quality.ScanLQ),
                Date = DateTime.UtcNow,
                Protocol = DownloadProtocol.Torrent,
                Languages = new List<Language>()
            });

            Subject.Merge(_from.Id, _to.Id);

            Db.Single<Blocklist>().WorkIds.Should().Equal(_to.Id);
        }
    }
}
