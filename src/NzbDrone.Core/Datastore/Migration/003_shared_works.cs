using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using Dapper;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(3)]
    public class SharedWorks : NzbDroneMigrationBase
    {
        private static readonly string[] MergeStatements =
        {
            "UPDATE \"WorkLinks\" SET \"WorkId\" = @NewId WHERE \"WorkId\" = @OldId",
            "DELETE FROM \"WorkFileWorks\" WHERE \"WorkId\" = @OldId AND \"WorkFileId\" IN (SELECT \"WorkFileId\" FROM \"WorkFileWorks\" WHERE \"WorkId\" = @NewId)",
            "UPDATE \"WorkFileWorks\" SET \"WorkId\" = @NewId WHERE \"WorkId\" = @OldId",
            "DELETE FROM \"WorkBindings\" WHERE \"ParentWorkId\" = @OldId AND EXISTS (SELECT 1 FROM \"WorkBindings\" AS \"Kept\" WHERE \"Kept\".\"SeriesId\" = \"WorkBindings\".\"SeriesId\" AND \"Kept\".\"ParentWorkId\" = @NewId AND \"Kept\".\"ChildWorkId\" = \"WorkBindings\".\"ChildWorkId\")",
            "UPDATE \"WorkBindings\" SET \"ParentWorkId\" = @NewId WHERE \"ParentWorkId\" = @OldId",
            "DELETE FROM \"WorkBindings\" WHERE \"ChildWorkId\" = @OldId AND EXISTS (SELECT 1 FROM \"WorkBindings\" AS \"Kept\" WHERE \"Kept\".\"SeriesId\" = \"WorkBindings\".\"SeriesId\" AND \"Kept\".\"ChildWorkId\" = @NewId AND \"Kept\".\"ParentWorkId\" = \"WorkBindings\".\"ParentWorkId\")",
            "UPDATE \"WorkBindings\" SET \"ChildWorkId\" = @NewId WHERE \"ChildWorkId\" = @OldId",
            "DELETE FROM \"WorkBindings\" WHERE \"ParentWorkId\" = \"ChildWorkId\"",
            "DELETE FROM \"WorkCollectionMembers\" WHERE \"WorkId\" = @OldId AND \"CollectionId\" IN (SELECT \"CollectionId\" FROM \"WorkCollectionMembers\" WHERE \"WorkId\" = @NewId)",
            "UPDATE \"WorkCollectionMembers\" SET \"WorkId\" = @NewId WHERE \"WorkId\" = @OldId",
            "UPDATE \"History\" SET \"WorkId\" = @NewId WHERE \"WorkId\" = @OldId",
            "DELETE FROM \"Works\" WHERE \"Id\" = @OldId"
        };

        protected override void MainDbUpgrade()
        {
            Create.TableForModel("WorkLinks")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("WorkId").AsInt32().NotNullable()
                .WithColumn("Monitored").AsBoolean().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().Nullable()
                .WithColumn("AbsoluteNumber").AsInt32().Nullable()
                .WithColumn("InEdition").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("InMonitoredEdition").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("LastSearchTime").AsDateTimeOffset().Nullable()
                .WithColumn("Added").AsDateTimeOffset().NotNullable();

            Execute.Sql(@"INSERT INTO ""WorkLinks"" (""SeriesId"", ""WorkId"", ""Monitored"", ""VolumeNumber"", ""AbsoluteNumber"", ""InEdition"", ""LastSearchTime"", ""Added"")
                          SELECT ""SeriesId"", ""Id"", ""Monitored"", ""VolumeNumber"", ""AbsoluteNumber"", ""InEdition"", ""LastSearchTime"", ""Added"" FROM ""Works""");

            Delete.Index("IX_WorkBindings_ParentWorkId_ChildWorkId").OnTable("WorkBindings");
            Create.Index("IX_WorkBindings_SeriesId_ParentWorkId_ChildWorkId").OnTable("WorkBindings")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("ParentWorkId").Ascending()
                .OnColumn("ChildWorkId").Ascending()
                .WithOptions().Unique();
            Create.Index("IX_WorkBindings_ParentWorkId").OnTable("WorkBindings").OnColumn("ParentWorkId");

            Execute.WithConnection(MergeSharedWorks);

            Alter.Table("WorkCollections").AddColumn("Monitored").AsBoolean().NotNullable().WithDefaultValue(false);

            Delete.Index("IX_Works_SeriesId_ForeignWorkId").OnTable("Works");

            Delete.Column("SeriesId").FromTable("Works");
            Delete.Column("Monitored").FromTable("Works");
            Delete.Column("VolumeNumber").FromTable("Works");
            Delete.Column("AbsoluteNumber").FromTable("Works");
            Delete.Column("InEdition").FromTable("Works");
            Delete.Column("LastSearchTime").FromTable("Works");
            Delete.Column("Added").FromTable("Works");

            Create.Index("IX_Works_ForeignWorkId").OnTable("Works").OnColumn("ForeignWorkId").Unique();
            Create.Index("IX_WorkLinks_SeriesId_WorkId").OnTable("WorkLinks")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("WorkId").Ascending()
                .WithOptions().Unique();
            Create.Index("IX_WorkLinks_WorkId").OnTable("WorkLinks").OnColumn("WorkId");
        }

        private static void MergeSharedWorks(IDbConnection conn, IDbTransaction tran)
        {
            var replacements = conn.Query<WorkRow3>("SELECT \"Id\", \"ForeignWorkId\" FROM \"Works\" ORDER BY \"Id\"", transaction: tran)
                .GroupBy(w => w.ForeignWorkId)
                .SelectMany(g => g.Skip(1).Select(w => new { OldId = w.Id, NewId = g.First().Id }))
                .ToList();

            if (replacements.Count == 0)
            {
                return;
            }

            foreach (var replacement in replacements)
            {
                foreach (var sql in MergeStatements)
                {
                    conn.Execute(sql, replacement, transaction: tran);
                }
            }

            var newIds = replacements.ToDictionary(r => r.OldId, r => r.NewId);
            var blocklist = conn.Query<BlocklistRow3>("SELECT \"Id\", \"WorkIds\" FROM \"Blocklist\"", transaction: tran)
                .Select(row => new { row.Id, Before = row.WorkIds, After = JsonSerializer.Serialize(JsonSerializer.Deserialize<List<int>>(row.WorkIds).Select(id => newIds.GetValueOrDefault(id, id)).Distinct()) })
                .Where(row => row.Before != row.After)
                .Select(row => new { row.Id, WorkIds = row.After })
                .ToList();

            conn.Execute("UPDATE \"Blocklist\" SET \"WorkIds\" = @WorkIds WHERE \"Id\" = @Id", blocklist, transaction: tran);
        }

        private class WorkRow3
        {
            public int Id { get; set; }
            public string ForeignWorkId { get; set; }
        }

        private class BlocklistRow3
        {
            public int Id { get; set; }
            public string WorkIds { get; set; }
        }
    }
}
