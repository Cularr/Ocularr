using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedSeriesExternalLinks : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedSeriesExternalLinks(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""SeriesExternalLinks""
                                     WHERE ""Id"" IN (
                                     SELECT ""SeriesExternalLinks"".""Id"" FROM ""SeriesExternalLinks""
                                     LEFT OUTER JOIN ""Series""
                                     ON ""SeriesExternalLinks"".""SeriesId"" = ""Series"".""Id""
                                     WHERE ""Series"".""Id"" IS NULL)");
        }
    }
}
