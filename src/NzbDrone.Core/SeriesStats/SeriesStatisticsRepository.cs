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
    }

    public class SeriesStatisticsRepository : ISeriesStatisticsRepository
    {
        private const string _selectChaptersTemplate = "SELECT /**select**/ FROM \"Works\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
        private const string _selectWorkFilesTemplate = "SELECT /**select**/ FROM \"WorkFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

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

            return MapResults(Query(ChaptersBuilder(time).Where<Work>(x => x.SeriesId == seriesId), _selectChaptersTemplate),
                Query(WorkFilesBuilder().Where<WorkFile>(x => x.SeriesId == seriesId), _selectWorkFilesTemplate));
        }

        private List<VolumeStatistics> MapResults(List<VolumeStatistics> chaptersResult, List<VolumeStatistics> filesResult)
        {
            chaptersResult.ForEach(e =>
            {
                var file = filesResult.SingleOrDefault(f => f.SeriesId == e.SeriesId & f.VolumeNumber == e.VolumeNumber);

                e.SizeOnDisk = file?.SizeOnDisk ?? 0;
                e.ReleaseGroupsString = file?.ReleaseGroupsString;
                e.ReleaseTypesString = file?.ReleaseTypesString;
                e.WorkFileQualitiesString = file?.WorkFileQualitiesString;
            });

            return chaptersResult;
        }

        private List<VolumeStatistics> Query(SqlBuilder builder, string template)
        {
            var sql = builder.AddTemplate(template).LogQuery();

            using (var conn = _database.OpenConnection())
            {
                return conn.Query<VolumeStatistics>(sql.RawSql, sql.Parameters).ToList();
            }
        }

        private SqlBuilder ChaptersBuilder(DateTime currentDate)
        {
            var parameters = new DynamicParameters();
            parameters.Add("currentDate", currentDate, null);

            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";
            var falseIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "false" : "0";

            return new SqlBuilder(_database.DatabaseType)
            .Select($@"""Works"".""SeriesId"" AS SeriesId,
                             ""Works"".""VolumeNumber"",
                             COUNT(*) AS TotalChapterCount,
                             SUM(CASE WHEN ""ReleaseDateUtc"" <= @currentDate OR ""FileState"" IN (1, 2) THEN 1 ELSE 0 END) AS AvailableChapterCount,
                             SUM(CASE WHEN (""Monitored"" = {trueIndicator} AND ""ReleaseDateUtc"" <= @currentDate) OR ""FileState"" IN (1, 2) THEN 1 ELSE 0 END) AS ChapterCount,
                             SUM(CASE WHEN ""FileState"" IN (1, 2) THEN 1 ELSE 0 END) AS WorkFileCount,
                             SUM(CASE WHEN ""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END) AS MonitoredChapterCount,
                             MIN(CASE WHEN ""ReleaseDateUtc"" < @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""ReleaseDateUtc"" END) AS NextReleasingString,
                             MAX(CASE WHEN ""ReleaseDateUtc"" >= @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""ReleaseDateUtc"" END) AS PreviousReleasingString,
                             MAX(""ReleaseDate"") AS LastReleasedString",
                parameters)
            .Where(@"(""Works"".""Kind"" = 1 OR (""Works"".""Kind"" = 2 AND NOT EXISTS (SELECT 1 FROM ""Works"" AS ""AxisChapters"" WHERE ""AxisChapters"".""SeriesId"" = ""Works"".""SeriesId"" AND ""AxisChapters"".""Kind"" = 1)))")
            .GroupBy<Work>(x => x.SeriesId)
            .GroupBy<Work>(x => x.VolumeNumber);
        }

        private SqlBuilder WorkFilesBuilder()
        {
            if (_database.DatabaseType == DatabaseType.SQLite)
            {
                return new SqlBuilder(_database.DatabaseType)
                .Select(@"""SeriesId"",
                            ""VolumeNumber"",
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            GROUP_CONCAT(""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            GROUP_CONCAT(""ReleaseType"", '|') AS ReleaseTypesString,
                            GROUP_CONCAT(JSON_EXTRACT(""Quality"", '$.quality'), '|') AS WorkFileQualitiesString")
                .GroupBy<WorkFile>(x => x.SeriesId)
                .GroupBy<WorkFile>(x => x.VolumeNumber);
            }

            return new SqlBuilder(_database.DatabaseType)
                .Select(@"""SeriesId"",
                            ""VolumeNumber"",
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            string_agg(DISTINCT ""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            string_agg(DISTINCT ""ReleaseType""::text, '|') AS ReleaseTypesString,
                            string_agg(DISTINCT ""Quality""::json->>'quality', '|') AS WorkFileQualitiesString")
                .GroupBy<WorkFile>(x => x.SeriesId)
                .GroupBy<WorkFile>(x => x.VolumeNumber);
        }
    }
}
