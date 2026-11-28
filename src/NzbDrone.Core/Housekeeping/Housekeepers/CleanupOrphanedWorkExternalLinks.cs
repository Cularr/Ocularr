using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkExternalLinks : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkExternalLinks(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""WorkExternalLinks""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkExternalLinks"".""Id"" FROM ""WorkExternalLinks""
                                     LEFT OUTER JOIN ""Works""
                                     ON ""WorkExternalLinks"".""WorkId"" = ""Works"".""Id""
                                     WHERE ""Works"".""Id"" IS NULL)");
        }
    }
}
