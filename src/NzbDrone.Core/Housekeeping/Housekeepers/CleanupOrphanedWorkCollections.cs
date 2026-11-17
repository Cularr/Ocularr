using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkCollections : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkCollections(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""WorkCollections""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkCollections"".""Id"" FROM ""WorkCollections""
                                     LEFT OUTER JOIN ""Series""
                                     ON ""WorkCollections"".""SeriesId"" = ""Series"".""Id""
                                     WHERE ""Series"".""Id"" IS NULL)");
        }
    }
}
