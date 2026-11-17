using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkBindings : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkBindings(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""WorkBindings""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkBindings"".""Id"" FROM ""WorkBindings""
                                     LEFT OUTER JOIN ""Series""
                                     ON ""WorkBindings"".""SeriesId"" = ""Series"".""Id""
                                     LEFT OUTER JOIN ""Works"" AS ""Parent""
                                     ON ""WorkBindings"".""ParentWorkId"" = ""Parent"".""Id""
                                     LEFT OUTER JOIN ""Works"" AS ""Child""
                                     ON ""WorkBindings"".""ChildWorkId"" = ""Child"".""Id""
                                     WHERE ""Series"".""Id"" IS NULL OR ""Parent"".""Id"" IS NULL OR ""Child"".""Id"" IS NULL)");
        }
    }
}
