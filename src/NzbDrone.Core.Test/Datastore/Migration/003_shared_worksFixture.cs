using System;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class shared_worksFixture : MigrationTest<SharedWorks>
    {
        private const string SharedId = "0b0f7b6c-63a8-4d74-b6ad-6a4c63d2e823";

        private static void GivenWork(SharedWorks c, int id, int seriesId, string foreignWorkId, bool monitored, int? volumeNumber = null)
        {
            c.Insert.IntoTable("Works").Row(new
            {
                Id = id,
                SeriesId = seriesId,
                ForeignWorkId = foreignWorkId,
                Kind = 1,
                Number = 823,
                VolumeNumber = volumeNumber,
                Images = "[]",
                Monitored = monitored,
                Added = DateTime.UtcNow
            });
        }

        private static void GivenSharedWorks(SharedWorks c)
        {
            GivenWork(c, 1, 10, SharedId, true, 84);
            GivenWork(c, 2, 20, SharedId, false, 2016);
            GivenWork(c, 3, 20, "6f6f3a8e-4a3e-4b55-9d0f-1b8a3f0c2016", true, 2016);
        }

        [Test]
        public void should_merge_works_with_the_same_gutter_id_and_link_each_series()
        {
            using var db = WithDapperMigrationTestDb(GivenSharedWorks);

            db.Query<string>("SELECT \"ForeignWorkId\" FROM \"Works\" ORDER BY \"Id\"")
                .Should().Equal(SharedId, "6f6f3a8e-4a3e-4b55-9d0f-1b8a3f0c2016");

            db.Query<(int, int, bool, int?)>("SELECT \"SeriesId\", \"WorkId\", \"Monitored\", \"VolumeNumber\" FROM \"WorkLinks\" ORDER BY \"SeriesId\", \"WorkId\"")
                .Should().Equal((10, 1, true, 84), (20, 1, false, 2016), (20, 3, true, 2016));
        }

        [Test]
        public void should_point_references_of_merged_works_to_the_kept_work()
        {
            using var db = WithDapperMigrationTestDb(c =>
            {
                GivenSharedWorks(c);

                c.Insert.IntoTable("WorkFileWorks").Row(new { WorkFileId = 5, WorkId = 1 });
                c.Insert.IntoTable("WorkFileWorks").Row(new { WorkFileId = 5, WorkId = 2 });
                c.Insert.IntoTable("WorkFileWorks").Row(new { WorkFileId = 6, WorkId = 2 });
                c.Insert.IntoTable("WorkBindings").Row(new { SeriesId = 20, ParentWorkId = 3, ChildWorkId = 2 });
                c.Insert.IntoTable("WorkCollectionMembers").Row(new { SeriesId = 20, CollectionId = 7, WorkId = 2, Position = 1 });
                c.Insert.IntoTable("History").Row(new { WorkId = 2, SeriesId = 20, SourceTitle = "WSTM", Date = DateTime.UtcNow, Quality = "{}", Data = "{}", Languages = "[]" });
                c.Insert.IntoTable("Blocklist").Row(new { SeriesId = 20, WorkIds = "[2,3]", SourceTitle = "WSTM", Quality = "{\"quality\": 1}", Date = DateTime.UtcNow, Protocol = "torrent", Languages = "[]", IndexerFlags = 0, ReleaseType = 0 });
            });

            db.Query<(int, int)>("SELECT \"WorkFileId\", \"WorkId\" FROM \"WorkFileWorks\" ORDER BY \"WorkFileId\", \"WorkId\"")
                .Should().Equal((5, 1), (6, 1));
            db.Query<(int, int)>("SELECT \"ParentWorkId\", \"ChildWorkId\" FROM \"WorkBindings\"").Should().Equal((3, 1));
            db.Query<int>("SELECT \"WorkId\" FROM \"WorkCollectionMembers\"").Should().Equal(1);
            db.Query<int>("SELECT \"WorkId\" FROM \"History\"").Should().Equal(1);
            db.Query<string>("SELECT \"WorkIds\" FROM \"Blocklist\"").Should().Equal("[1,3]");
        }

        [Test]
        public void should_merge_three_copies_with_the_same_file()
        {
            using var db = WithDapperMigrationTestDb(c =>
            {
                GivenWork(c, 1, 10, SharedId, true);
                GivenWork(c, 2, 20, SharedId, true);
                GivenWork(c, 3, 30, SharedId, true);

                c.Insert.IntoTable("WorkFileWorks").Row(new { WorkFileId = 5, WorkId = 2 });
                c.Insert.IntoTable("WorkFileWorks").Row(new { WorkFileId = 5, WorkId = 3 });
            });

            db.Query<int>("SELECT \"Id\" FROM \"Works\"").Should().Equal(1);
            db.Query<(int, int)>("SELECT \"WorkFileId\", \"WorkId\" FROM \"WorkFileWorks\"").Should().Equal((5, 1));
        }

        [Test]
        public void should_keep_the_same_binding_in_each_series()
        {
            using var db = WithDapperMigrationTestDb(c =>
            {
                GivenWork(c, 1, 10, SharedId, true);
                GivenWork(c, 2, 20, SharedId, true);
                GivenWork(c, 3, 10, "6f6f3a8e-4a3e-4b55-9d0f-1b8a3f0c2016", true);
                GivenWork(c, 4, 20, "6f6f3a8e-4a3e-4b55-9d0f-1b8a3f0c2016", true);

                c.Insert.IntoTable("WorkBindings").Row(new { SeriesId = 10, ParentWorkId = 3, ChildWorkId = 1 });
                c.Insert.IntoTable("WorkBindings").Row(new { SeriesId = 20, ParentWorkId = 4, ChildWorkId = 2 });
            });

            db.Query<(int, int, int)>("SELECT \"SeriesId\", \"ParentWorkId\", \"ChildWorkId\" FROM \"WorkBindings\" ORDER BY \"SeriesId\"")
                .Should().Equal((10, 3, 1), (20, 3, 1));
        }

        [Test]
        public void should_keep_one_work_per_gutter_id()
        {
            using var db = WithDapperMigrationTestDb(GivenSharedWorks);

            var sql = db.GetType().Name.StartsWith("SQLite", StringComparison.OrdinalIgnoreCase)
                ? "SELECT sql FROM sqlite_master WHERE type = 'index' AND name = 'IX_Works_ForeignWorkId'"
                : "SELECT indexdef FROM pg_indexes WHERE indexname = 'IX_Works_ForeignWorkId'";

            db.Query<string>(sql).Single().Should().Contain("UNIQUE");
        }
    }
}
