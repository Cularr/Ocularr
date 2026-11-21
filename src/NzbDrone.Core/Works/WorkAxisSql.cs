using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Works
{
    public static class WorkAxisSql
    {
        public static string Condition(DatabaseType databaseType)
        {
            var trueIndicator = databaseType == DatabaseType.PostgreSQL ? "true" : "1";
            var chapter = (int)WorkKind.Chapter;
            var volume = (int)WorkKind.Volume;
            var magazine = (int)WorkKind.Magazine;

            var boundChapters = $@"SELECT 1 FROM ""WorkBindings"" AS ""AxisBindings""
                         INNER JOIN ""Works"" AS ""BoundChapters"" ON ""BoundChapters"".""Id"" = ""AxisBindings"".""ChildWorkId"" AND ""BoundChapters"".""Kind"" = {chapter}
                         INNER JOIN ""Works"" AS ""BoundVolumes"" ON ""BoundVolumes"".""Id"" = ""AxisBindings"".""ParentWorkId"" AND ""BoundVolumes"".""Kind"" = {volume}
                         WHERE ""AxisBindings"".""SeriesId"" = ""WorkLinks"".""SeriesId""";

            return $@"(""WorkLinks"".""InEdition"" = {trueIndicator} AND (""Works"".""Kind"" IN ({chapter}, {magazine}) OR (""Works"".""Kind"" = {volume} AND NOT EXISTS ({boundChapters} AND ""AxisBindings"".""ParentWorkId"" = ""Works"".""Id"")
                         AND (EXISTS ({boundChapters}) OR NOT EXISTS (SELECT 1 FROM ""WorkLinks"" AS ""AxisLinks""
                         INNER JOIN ""Works"" AS ""AxisChapters"" ON ""AxisChapters"".""Id"" = ""AxisLinks"".""WorkId""
                         WHERE ""AxisLinks"".""SeriesId"" = ""WorkLinks"".""SeriesId"" AND ""AxisChapters"".""Kind"" = {chapter} AND ""AxisLinks"".""InEdition"" = {trueIndicator})))))";
        }
    }
}
