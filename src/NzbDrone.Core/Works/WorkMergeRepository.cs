using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public interface IWorkMergeRepository
    {
        void Merge(int fromWorkId, int toWorkId);
    }

    public class WorkMergeRepository : IWorkMergeRepository
    {
        private static readonly string[] MergeStatements =
        {
            "DELETE FROM \"WorkLinks\" WHERE \"WorkId\" = @From AND \"SeriesId\" IN (SELECT \"SeriesId\" FROM \"WorkLinks\" WHERE \"WorkId\" = @To)",
            "UPDATE \"WorkLinks\" SET \"WorkId\" = @To WHERE \"WorkId\" = @From",
            "DELETE FROM \"WorkFileWorks\" WHERE \"WorkId\" = @From AND \"WorkFileId\" IN (SELECT \"WorkFileId\" FROM \"WorkFileWorks\" WHERE \"WorkId\" = @To)",
            "UPDATE \"WorkFileWorks\" SET \"WorkId\" = @To WHERE \"WorkId\" = @From",
            "DELETE FROM \"WorkBindings\" WHERE \"ParentWorkId\" = @From AND EXISTS (SELECT 1 FROM \"WorkBindings\" AS \"Kept\" WHERE \"Kept\".\"SeriesId\" = \"WorkBindings\".\"SeriesId\" AND \"Kept\".\"ParentWorkId\" = @To AND \"Kept\".\"ChildWorkId\" = \"WorkBindings\".\"ChildWorkId\")",
            "UPDATE \"WorkBindings\" SET \"ParentWorkId\" = @To WHERE \"ParentWorkId\" = @From",
            "DELETE FROM \"WorkBindings\" WHERE \"ChildWorkId\" = @From AND EXISTS (SELECT 1 FROM \"WorkBindings\" AS \"Kept\" WHERE \"Kept\".\"SeriesId\" = \"WorkBindings\".\"SeriesId\" AND \"Kept\".\"ChildWorkId\" = @To AND \"Kept\".\"ParentWorkId\" = \"WorkBindings\".\"ParentWorkId\")",
            "UPDATE \"WorkBindings\" SET \"ChildWorkId\" = @To WHERE \"ChildWorkId\" = @From",
            "DELETE FROM \"WorkBindings\" WHERE \"ParentWorkId\" = \"ChildWorkId\"",
            "DELETE FROM \"WorkCollectionMembers\" WHERE \"WorkId\" = @From AND \"CollectionId\" IN (SELECT \"CollectionId\" FROM \"WorkCollectionMembers\" WHERE \"WorkId\" = @To)",
            "UPDATE \"WorkCollectionMembers\" SET \"WorkId\" = @To WHERE \"WorkId\" = @From",
            "UPDATE \"History\" SET \"WorkId\" = @To WHERE \"WorkId\" = @From",
            "DELETE FROM \"Works\" WHERE \"Id\" = @From"
        };

        private readonly IMainDatabase _database;

        public WorkMergeRepository(IMainDatabase database)
        {
            _database = database;
        }

        public void Merge(int fromWorkId, int toWorkId)
        {
            var merge = new { From = fromWorkId, To = toWorkId };

            using (var conn = _database.OpenConnection())
            using (var transaction = conn.BeginTransaction())
            {
                foreach (var sql in MergeStatements)
                {
                    conn.Execute(sql, merge, transaction);
                }

                var blocklist = conn.Query<BlocklistEntry>("SELECT \"Id\", \"WorkIds\" FROM \"Blocklist\"", transaction: transaction)
                    .Select(row => new { row.Id, WorkIds = STJson.Deserialize<List<int>>(row.WorkIds) })
                    .Where(row => row.WorkIds.Contains(fromWorkId))
                    .Select(row => new { row.Id, WorkIds = STJson.ToJson(row.WorkIds.Select(id => id == fromWorkId ? toWorkId : id).Distinct().ToList()) })
                    .ToList();

                conn.Execute("UPDATE \"Blocklist\" SET \"WorkIds\" = @WorkIds WHERE \"Id\" = @Id", blocklist, transaction);

                transaction.Commit();
            }
        }

        private readonly record struct BlocklistEntry(int Id, string WorkIds);
    }
}
