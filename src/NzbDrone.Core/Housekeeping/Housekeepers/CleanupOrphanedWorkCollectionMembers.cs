using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkCollectionMembers : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkCollectionMembers(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""WorkCollectionMembers""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkCollectionMembers"".""Id"" FROM ""WorkCollectionMembers""
                                     LEFT OUTER JOIN ""Series""
                                     ON ""WorkCollectionMembers"".""SeriesId"" = ""Series"".""Id""
                                     LEFT OUTER JOIN ""WorkCollections"" AS ""Collection""
                                     ON ""WorkCollectionMembers"".""CollectionId"" = ""Collection"".""Id""
                                     LEFT OUTER JOIN ""Works"" AS ""Work""
                                     ON ""WorkCollectionMembers"".""WorkId"" = ""Work"".""Id""
                                     WHERE ""Series"".""Id"" IS NULL OR ""Collection"".""Id"" IS NULL OR ""Work"".""Id"" IS NULL)");
        }
    }
}
