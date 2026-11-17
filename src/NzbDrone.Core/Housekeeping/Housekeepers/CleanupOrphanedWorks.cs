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
            mapper.Execute(@"DELETE FROM ""WorkLinks""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkLinks"".""Id"" FROM ""WorkLinks""
                                     LEFT OUTER JOIN ""Works""
                                     ON ""WorkLinks"".""WorkId"" = ""Works"".""Id""
                                     WHERE ""Works"".""Id"" IS NULL)");

            mapper.Execute(@"DELETE FROM ""WorkLinks""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkLinks"".""Id"" FROM ""WorkLinks""
                                     LEFT OUTER JOIN ""Series""
                                     ON ""WorkLinks"".""SeriesId"" = ""Series"".""Id""
                                     WHERE ""Series"".""Id"" IS NULL)");

            mapper.Execute(@"DELETE FROM ""Works""
                                     WHERE ""Id"" NOT IN (
                                     SELECT ""WorkId"" FROM ""WorkLinks"")");
        }
    }
}
