using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public static class WorkAxisSql
    {
        public static string Condition(DatabaseType databaseType)
        {
            var trueIndicator = databaseType == DatabaseType.PostgreSQL ? "true" : "1";

            return $@"(""WorkLinks"".""InEdition"" = {trueIndicator} AND (""Works"".""Kind"" IN (1, 3) OR (""Works"".""Kind"" = 2 AND NOT EXISTS (SELECT 1 FROM ""WorkLinks"" AS ""AxisLinks""
                         INNER JOIN ""Works"" AS ""AxisChapters"" ON ""AxisChapters"".""Id"" = ""AxisLinks"".""WorkId""
                         WHERE ""AxisLinks"".""SeriesId"" = ""WorkLinks"".""SeriesId"" AND ""AxisChapters"".""Kind"" = 1 AND ""AxisLinks"".""InEdition"" = {trueIndicator}))))";
        }
    }
}
