using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorks : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorks(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""Works""
                                     WHERE ""Id"" IN (
                                     SELECT ""Works"".""Id"" FROM ""Works""
                                     LEFT OUTER JOIN ""Series""
                                     ON ""Works"".""SeriesId"" = ""Series"".""Id""
                                     WHERE ""Series"".""Id"" IS NULL)");
        }
    }
}
