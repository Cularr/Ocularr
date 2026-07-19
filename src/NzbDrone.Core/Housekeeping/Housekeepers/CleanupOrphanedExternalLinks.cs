using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedExternalLinks : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedExternalLinks(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""ExternalLinks""
                                     WHERE ""Id"" IN (
                                     SELECT ""ExternalLinks"".""Id"" FROM ""ExternalLinks""
                                     LEFT OUTER JOIN ""Series""
                                     ON ""ExternalLinks"".""SeriesId"" = ""Series"".""Id""
                                     WHERE ""Series"".""Id"" IS NULL)");
        }
    }
}
