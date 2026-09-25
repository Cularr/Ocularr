using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.SeriesStats
{
    public interface ISeriesStatisticsRepository
    {
        List<VolumeStatistics> SeriesStatistics();
        List<VolumeStatistics> SeriesStatistics(int seriesId);
    }

    public class SeriesStatisticsRepository : ISeriesStatisticsRepository
    {
        private const string _selectChaptersTemplate = "SELECT /**select**/ FROM \"Chapters\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
        private const string _selectChapterFilesTemplate = "SELECT /**select**/ FROM \"ChapterFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

        private readonly IMainDatabase _database;

        public SeriesStatisticsRepository(IMainDatabase database)
        {
            _database = database;
        }

        public List<VolumeStatistics> SeriesStatistics()
        {
            var time = DateTime.UtcNow;
            return MapResults(Query(ChaptersBuilder(time), _selectChaptersTemplate),
                Query(ChapterFilesBuilder(), _selectChapterFilesTemplate));
        }

        public List<VolumeStatistics> SeriesStatistics(int seriesId)
        {
            var time = DateTime.UtcNow;

            return MapResults(Query(ChaptersBuilder(time).Where<Chapter>(x => x.SeriesId == seriesId), _selectChaptersTemplate),
                Query(ChapterFilesBuilder().Where<ChapterFile>(x => x.SeriesId == seriesId), _selectChapterFilesTemplate));
        }

        private List<VolumeStatistics> MapResults(List<VolumeStatistics> chaptersResult, List<VolumeStatistics> filesResult)
        {
            chaptersResult.ForEach(e =>
            {
                var file = filesResult.SingleOrDefault(f => f.SeriesId == e.SeriesId & f.VolumeNumber == e.VolumeNumber);

                e.SizeOnDisk = file?.SizeOnDisk ?? 0;
                e.ReleaseGroupsString = file?.ReleaseGroupsString;
                e.ReleaseTypesString = file?.ReleaseTypesString;
                e.ChapterFileQualitiesString = file?.ChapterFileQualitiesString;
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
            .Select($@"""Chapters"".""SeriesId"" AS SeriesId,
                             ""Chapters"".""VolumeNumber"",
                             COUNT(*) AS TotalChapterCount,
                             SUM(CASE WHEN ""ReleaseDateUtc"" <= @currentDate OR ""ChapterFileId"" > 0 THEN 1 ELSE 0 END) AS AvailableChapterCount,
                             SUM(CASE WHEN (""Monitored"" = {trueIndicator} AND ""ReleaseDateUtc"" <= @currentDate) OR ""ChapterFileId"" > 0 THEN 1 ELSE 0 END) AS ChapterCount,
                             SUM(CASE WHEN ""ChapterFileId"" > 0 THEN 1 ELSE 0 END) AS ChapterFileCount,
                             SUM(CASE WHEN ""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END) AS MonitoredChapterCount,
                             MIN(CASE WHEN ""ReleaseDateUtc"" < @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""ReleaseDateUtc"" END) AS NextReleasingString,
                             MAX(CASE WHEN ""ReleaseDateUtc"" >= @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""ReleaseDateUtc"" END) AS PreviousReleasingString,
                             MAX(""ReleaseDate"") AS LastReleasedString",
                parameters)
            .GroupBy<Chapter>(x => x.SeriesId)
            .GroupBy<Chapter>(x => x.VolumeNumber);
        }

        private SqlBuilder ChapterFilesBuilder()
        {
            if (_database.DatabaseType == DatabaseType.SQLite)
            {
                return new SqlBuilder(_database.DatabaseType)
                .Select(@"""SeriesId"",
                            ""VolumeNumber"",
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            GROUP_CONCAT(""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            GROUP_CONCAT(""ReleaseType"", '|') AS ReleaseTypesString,
                            GROUP_CONCAT(JSON_EXTRACT(""Quality"", '$.quality'), '|') AS ChapterFileQualitiesString")
                .GroupBy<ChapterFile>(x => x.SeriesId)
                .GroupBy<ChapterFile>(x => x.VolumeNumber);
            }

            return new SqlBuilder(_database.DatabaseType)
                .Select(@"""SeriesId"",
                            ""VolumeNumber"",
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            string_agg(DISTINCT ""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            string_agg(DISTINCT ""ReleaseType""::text, '|') AS ReleaseTypesString,
                            string_agg(DISTINCT ""Quality""::json->>'quality', '|') AS ChapterFileQualitiesString")
                .GroupBy<ChapterFile>(x => x.SeriesId)
                .GroupBy<ChapterFile>(x => x.VolumeNumber);
        }
    }
}
