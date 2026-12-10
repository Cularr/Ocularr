using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.SeriesStats
{
    public interface ISeriesStatisticsRepository
    {
        List<VolumeStatistics> SeriesStatistics();
        List<VolumeStatistics> SeriesStatistics(int seriesId);
        List<VolumeStatistics> VolumeStatistics();
        List<VolumeStatistics> VolumeStatistics(int seriesId);
        Dictionary<int, int> HiddenEditionsMonitored(int? seriesId = null);
    }

    public class SeriesStatisticsRepository : ISeriesStatisticsRepository
    {
        private const string _selectChaptersTemplate = "SELECT /**select**/ FROM \"Works\" JOIN \"WorkLinks\" ON \"WorkLinks\".\"WorkId\" = \"Works\".\"Id\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
        private const string _selectWorkFilesTemplate = "SELECT /**select**/ FROM \"WorkFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

        private const string HasFileSql = @"""Works"".""FileState"" IN (1, 2)";
        private const string SelectedVolumeHeldSql = @"COALESCE(""SelectedVolumes"".""IsHeld"", 1) = 1";
        private const string OtherVolumeFileSql = @"SELECT 1 FROM ""WorkFileWorks"" AS ""OtherFileWorks"" INNER JOIN ""Works"" AS ""OtherVolumes"" ON ""OtherVolumes"".""Id"" = ""OtherFileWorks"".""WorkId"" AND ""OtherVolumes"".""Kind"" = 2 WHERE ""OtherFileWorks"".""WorkFileId"" = ""WorkFileWorks"".""WorkFileId"" AND ""OtherVolumes"".""Id"" <> ""VolumeMembers"".""VolumeId""";

        private readonly IMainDatabase _database;

        public SeriesStatisticsRepository(IMainDatabase database)
        {
            _database = database;
        }

        public List<VolumeStatistics> SeriesStatistics()
        {
            var time = DateTime.UtcNow;
            return MapResults(Query(ChaptersBuilder(time), _selectChaptersTemplate),
                Query(WorkFilesBuilder(), _selectWorkFilesTemplate));
        }

        public List<VolumeStatistics> SeriesStatistics(int seriesId)
        {
            var time = DateTime.UtcNow;

            return MapResults(Query(ChaptersBuilder(time, seriesId).Where<Work>(x => x.SeriesId == seriesId), _selectChaptersTemplate),
                Query(WorkFilesBuilder().Where<WorkFile>(x => x.SeriesId == seriesId), _selectWorkFilesTemplate));
        }

        public List<VolumeStatistics> VolumeStatistics()
        {
            var time = DateTime.UtcNow;

            return MapResults(Query(VolumeChaptersBuilder(time), _selectChaptersTemplate),
                Query(VolumeWorkFilesBuilder(), _selectWorkFilesTemplate),
                x => (x.SeriesId, x.WorkId));
        }

        public List<VolumeStatistics> VolumeStatistics(int seriesId)
        {
            var time = DateTime.UtcNow;

            return MapResults(Query(VolumeChaptersBuilder(time).Where<Work>(x => x.SeriesId == seriesId), _selectChaptersTemplate),
                Query(VolumeWorkFilesBuilder().Where<WorkFile>(x => x.SeriesId == seriesId), _selectWorkFilesTemplate),
                x => (x.SeriesId, x.WorkId));
        }

        public Dictionary<int, int> HiddenEditionsMonitored(int? seriesId = null)
        {
            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";
            var seriesFilter = seriesId.HasValue ? @"AND ""WorkCollections"".""SeriesId"" = @seriesId" : string.Empty;
            var sql = $@"SELECT ""WorkCollections"".""SeriesId"" AS Key, COUNT(*) AS Value FROM ""WorkCollections""
                         INNER JOIN ""Series"" ON ""Series"".""Id"" = ""WorkCollections"".""SeriesId""
                         WHERE ""WorkCollections"".""Monitored"" = {trueIndicator} AND (""Series"".""SelectedCollectionId"" IS NULL OR ""Series"".""SelectedCollectionId"" <> ""WorkCollections"".""Id"")
                         {seriesFilter}
                         GROUP BY ""WorkCollections"".""SeriesId""";

            using (var conn = _database.OpenConnection())
            {
                return conn.Query<KeyValuePair<int, int>>(sql, new { seriesId }).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        private List<VolumeStatistics> MapResults(List<VolumeStatistics> chaptersResult, List<VolumeStatistics> filesResult)
        {
            return MapResults(chaptersResult, filesResult, x => (x.SeriesId, x.VolumeNumber));
        }

        private List<VolumeStatistics> MapResults(List<VolumeStatistics> chaptersResult, List<VolumeStatistics> filesResult, Func<VolumeStatistics, (int SeriesId, int Id)> key)
        {
            var files = filesResult.ToDictionary(key);
            var chapters = chaptersResult.Select(key).ToHashSet();

            chaptersResult.ForEach(e =>
            {
                var file = files.GetValueOrDefault(key(e));

                e.FileCount = file?.FileCount ?? 0;
                e.SizeOnDisk = file?.SizeOnDisk ?? 0;
                e.ReleaseGroupsString = file?.ReleaseGroupsString;
                e.ReleaseTypesString = file?.ReleaseTypesString;
                e.WorkFileQualitiesString = file?.WorkFileQualitiesString;
            });

            var unmatched = filesResult.Where(f => !chapters.Contains(key(f)));

            return chaptersResult.Concat(unmatched).ToList();
        }

        private List<VolumeStatistics> Query(SqlBuilder builder, string template)
        {
            var sql = builder.AddTemplate(template).LogQuery();

            using (var conn = _database.OpenConnection())
            {
                return conn.Query<VolumeStatistics>(sql.RawSql, sql.Parameters).ToList();
            }
        }

        private SqlBuilder ChaptersBuilder(DateTime currentDate, int? seriesId = null)
        {
            var edition = WorkAxisSql.Condition(_database.DatabaseType);
            var editionHasFile = $"({HasFileSql} AND {SelectedVolumeHeldSql})";
            var seriesHasFile = $"({HasFileSql} AND (NOT {edition} OR {SelectedVolumeHeldSql}))";

            return ChapterColumns(currentDate, @"COALESCE(""WorkLinks"".""VolumeNumber"", 0) AS VolumeNumber", seriesHasFile)
            .Select($@"SUM(CASE WHEN {edition} AND ({ChapterCountSql(editionHasFile)}) THEN 1 ELSE 0 END) AS EditionChapterCount,
                       SUM(CASE WHEN {edition} AND {editionHasFile} THEN 1 ELSE 0 END) AS EditionWorkFileCount")
            .LeftJoin($@"({SelectedVolumesSql(seriesId)}) AS ""SelectedVolumes"" ON ""SelectedVolumes"".""ChildWorkId"" = ""Works"".""Id"" AND ""SelectedVolumes"".""SeriesId"" = ""WorkLinks"".""SeriesId""", new { selectedSeriesId = seriesId })
            .Where(WorkAxisSql.SeriesCondition(_database.DatabaseType))
            .GroupBy<Work>(x => x.SeriesId)
            .GroupBy(@"COALESCE(""WorkLinks"".""VolumeNumber"", 0)");
        }

        private SqlBuilder VolumeChaptersBuilder(DateTime currentDate)
        {
            var volumeHeld = @"EXISTS (SELECT 1 FROM ""Works"" AS ""VolumeWorks"" WHERE ""VolumeWorks"".""Id"" = ""VolumeMembers"".""VolumeId"" AND ""VolumeWorks"".""FileState"" <> 0)";

            return ChapterColumns(currentDate, @"""VolumeMembers"".""VolumeId"" AS WorkId", $"({HasFileSql} AND {volumeHeld})")
            .Join($@"({VolumeMembersSql(false)}) AS ""VolumeMembers"" ON ""VolumeMembers"".""MemberId"" = ""Works"".""Id"" AND ""VolumeMembers"".""SeriesId"" = ""WorkLinks"".""SeriesId""")
            .GroupBy<Work>(x => x.SeriesId)
            .GroupBy(@"""VolumeMembers"".""VolumeId""");
        }

        private SqlBuilder ChapterColumns(DateTime currentDate, string groupColumn, string hasFile)
        {
            var parameters = new DynamicParameters();
            parameters.Add("currentDate", currentDate, null);

            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";
            var falseIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "false" : "0";

            return new SqlBuilder(_database.DatabaseType)
            .Select($@"""WorkLinks"".""SeriesId"" AS SeriesId,
                             {groupColumn},
                             COUNT(*) AS TotalChapterCount,
                             SUM(CASE WHEN ""ReleaseDateUtc"" IS NULL OR ""ReleaseDateUtc"" <= @currentDate OR {hasFile} THEN 1 ELSE 0 END) AS AvailableChapterCount,
                             SUM(CASE WHEN {ChapterCountSql(hasFile)} THEN 1 ELSE 0 END) AS ChapterCount,
                             SUM(CASE WHEN {hasFile} THEN 1 ELSE 0 END) AS WorkFileCount,
                             SUM(CASE WHEN ""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END) AS MonitoredChapterCount,
                             MIN(CASE WHEN ""ReleaseDateUtc"" < @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""ReleaseDateUtc"" END) AS NextReleasingString,
                             MAX(CASE WHEN ""ReleaseDateUtc"" >= @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""ReleaseDateUtc"" END) AS PreviousReleasingString,
                             MAX(""ReleaseDate"") AS LastReleasedString",
                parameters);
        }

        private string SelectedVolumesSql(int? seriesId)
        {
            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";
            var seriesFilter = seriesId.HasValue ? @"AND ""HeldLinks"".""SeriesId"" = @selectedSeriesId" : string.Empty;

            return $@"SELECT ""HeldBindings"".""ChildWorkId"", ""HeldBindings"".""SeriesId"", MAX(CASE WHEN ""HeldVolumes"".""FileState"" <> 0 THEN 1 ELSE 0 END) AS ""IsHeld"" FROM ""WorkLinks"" AS ""HeldLinks""
                      CROSS JOIN ""Works"" AS ""HeldVolumes""
                      CROSS JOIN ""WorkBindings"" AS ""HeldBindings""
                      WHERE ""HeldLinks"".""InEdition"" = {trueIndicator} AND ""HeldVolumes"".""Id"" = ""HeldLinks"".""WorkId"" AND ""HeldVolumes"".""Kind"" = 2
                      AND ""HeldBindings"".""ParentWorkId"" = ""HeldVolumes"".""Id"" AND ""HeldBindings"".""SeriesId"" = ""HeldLinks"".""SeriesId""
                      {seriesFilter}
                      GROUP BY ""HeldBindings"".""ChildWorkId"", ""HeldBindings"".""SeriesId""";
        }

        private string ChapterCountSql(string hasFile)
        {
            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

            return $@"(""Monitored"" = {trueIndicator} AND (""ReleaseDateUtc"" IS NULL OR ""ReleaseDateUtc"" <= @currentDate)) OR {hasFile}";
        }

        private string VolumeMembersSql(bool includeVolume)
        {
            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";
            var chapterBindings = @"FROM ""WorkBindings"" AS ""Bindings"" INNER JOIN ""Works"" AS ""Chapters"" ON ""Chapters"".""Id"" = ""Bindings"".""ChildWorkId"" AND ""Chapters"".""Kind"" = 1";
            var volumes = $@"SELECT ""Volumes"".""Id"", ""Volumes"".""Id"", ""VolumeLinks"".""SeriesId"" FROM ""Works"" AS ""Volumes""
                      INNER JOIN ""WorkLinks"" AS ""VolumeLinks"" ON ""VolumeLinks"".""WorkId"" = ""Volumes"".""Id""
                      WHERE ""Volumes"".""Kind"" = 2 AND ""VolumeLinks"".""InEdition"" = {trueIndicator}";

            var members = $@"SELECT ""Bindings"".""ParentWorkId"" AS ""VolumeId"", ""Bindings"".""ChildWorkId"" AS ""MemberId"", ""Bindings"".""SeriesId"" {chapterBindings}
                      INNER JOIN ""Works"" AS ""Volumes"" ON ""Volumes"".""Id"" = ""Bindings"".""ParentWorkId"" AND ""Volumes"".""Kind"" = 2
                      INNER JOIN ""WorkLinks"" AS ""VolumeLinks"" ON ""VolumeLinks"".""WorkId"" = ""Volumes"".""Id"" AND ""VolumeLinks"".""SeriesId"" = ""Bindings"".""SeriesId"" AND ""VolumeLinks"".""InEdition"" = {trueIndicator}";

            if (!includeVolume)
            {
                volumes += $@" AND NOT EXISTS (SELECT 1 {chapterBindings} WHERE ""Bindings"".""ParentWorkId"" = ""Volumes"".""Id"" AND ""Bindings"".""SeriesId"" = ""VolumeLinks"".""SeriesId"")";

                return $"{members} UNION ALL {volumes}";
            }

            var partials = $@"SELECT ""ChapterMembers"".""VolumeId"", ""PartBindings"".""ChildWorkId"" AS ""MemberId"", ""ChapterMembers"".""SeriesId"" FROM ({members}) AS ""ChapterMembers""
                      INNER JOIN ""WorkBindings"" AS ""PartBindings"" ON ""PartBindings"".""ParentWorkId"" = ""ChapterMembers"".""MemberId"" AND ""PartBindings"".""SeriesId"" = ""ChapterMembers"".""SeriesId""
                      INNER JOIN ""Works"" AS ""Parts"" ON ""Parts"".""Id"" = ""PartBindings"".""ChildWorkId"" AND ""Parts"".""Kind"" = 4";

            return $"{members} UNION ALL {partials} UNION ALL {volumes}";
        }

        private SqlBuilder WorkFilesBuilder()
        {
            return WorkFileColumns(@"COALESCE(""VolumeNumber"", 0) AS VolumeNumber")
                .GroupBy<WorkFile>(x => x.SeriesId)
                .GroupBy(@"COALESCE(""WorkFiles"".""VolumeNumber"", 0)");
        }

        private SqlBuilder VolumeWorkFilesBuilder()
        {
            return WorkFileColumns(@"""VolumeFiles"".""VolumeId"" AS WorkId")
                .Join($@"(SELECT DISTINCT ""VolumeMembers"".""VolumeId"", ""VolumeMembers"".""SeriesId"", ""WorkFileWorks"".""WorkFileId"" FROM ({VolumeMembersSql(true)}) AS ""VolumeMembers"" INNER JOIN ""WorkFileWorks"" ON ""WorkFileWorks"".""WorkId"" = ""VolumeMembers"".""MemberId"" INNER JOIN ""Works"" AS ""FileVolumes"" ON ""FileVolumes"".""Id"" = ""VolumeMembers"".""VolumeId"" WHERE ""VolumeMembers"".""MemberId"" = ""VolumeMembers"".""VolumeId"" OR (""FileVolumes"".""FileState"" <> 0 AND NOT EXISTS ({OtherVolumeFileSql} AND (""FileVolumes"".""FileState"" = 1 OR EXISTS ({MonitoredOtherEditionSql()}))))) AS ""VolumeFiles"" ON ""VolumeFiles"".""WorkFileId"" = ""WorkFiles"".""Id"" AND ""VolumeFiles"".""SeriesId"" = ""WorkFiles"".""SeriesId""")
                .GroupBy<WorkFile>(x => x.SeriesId)
                .GroupBy(@"""VolumeFiles"".""VolumeId""");
        }

        private string MonitoredOtherEditionSql()
        {
            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

            return $@"SELECT 1 FROM ""WorkCollectionMembers"" AS ""OtherMembers"" INNER JOIN ""WorkCollections"" AS ""OtherEditions"" ON ""OtherEditions"".""Id"" = ""OtherMembers"".""CollectionId"" AND ""OtherEditions"".""Monitored"" = {trueIndicator}
                      WHERE ""OtherMembers"".""WorkId"" = ""OtherVolumes"".""Id"" AND NOT EXISTS (SELECT 1 FROM ""WorkCollectionMembers"" AS ""SharedMembers"" WHERE ""SharedMembers"".""CollectionId"" = ""OtherEditions"".""Id"" AND ""SharedMembers"".""WorkId"" = ""VolumeMembers"".""VolumeId"")";
        }

        private SqlBuilder WorkFileColumns(string groupColumn)
        {
            if (_database.DatabaseType == DatabaseType.SQLite)
            {
                return new SqlBuilder(_database.DatabaseType)
                .Select($@"""WorkFiles"".""SeriesId"",
                            {groupColumn},
                            COUNT(*) AS FileCount,
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            GROUP_CONCAT(""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            GROUP_CONCAT(""ReleaseType"", '|') AS ReleaseTypesString,
                            GROUP_CONCAT(JSON_EXTRACT(""Quality"", '$.quality'), '|') AS WorkFileQualitiesString");
            }

            return new SqlBuilder(_database.DatabaseType)
                .Select($@"""WorkFiles"".""SeriesId"",
                            {groupColumn},
                            COUNT(*) AS FileCount,
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            string_agg(DISTINCT ""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            string_agg(DISTINCT ""ReleaseType""::text, '|') AS ReleaseTypesString,
                            string_agg(DISTINCT ""Quality""::json->>'quality', '|') AS WorkFileQualitiesString");
        }
    }
}
