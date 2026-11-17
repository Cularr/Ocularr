using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedWorkFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""WorkFileWorks""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkFileWorks"".""Id"" FROM ""WorkFileWorks""
                                     LEFT OUTER JOIN ""WorkFiles""
                                     ON ""WorkFileWorks"".""WorkFileId"" = ""WorkFiles"".""Id""
                                     LEFT OUTER JOIN ""WorkLinks""
                                     ON ""WorkFileWorks"".""WorkId"" = ""WorkLinks"".""WorkId""
                                     AND ""WorkFiles"".""SeriesId"" = ""WorkLinks"".""SeriesId""
                                     WHERE ""WorkLinks"".""Id"" IS NULL)");

            mapper.Execute(@"DELETE FROM ""WorkFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""WorkFiles"".""Id"" FROM ""WorkFiles""
                                     LEFT OUTER JOIN ""WorkFileWorks""
                                     ON ""WorkFiles"".""Id"" = ""WorkFileWorks"".""WorkFileId""
                                     WHERE ""WorkFileWorks"".""Id"" IS NULL)");
        }
    }
}
