using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Statistics;

public interface IStatisticsRepository
{
    LibraryStatistics GetLibraryStatistics(StatisticsFilter filter = null);
}

public class StatisticsRepository : IStatisticsRepository
{
    private const string _selectSeriesTemplate = "SELECT /**select**/ FROM \"Series\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _axisWorksCondition = @"(""Works"".""Kind"" = 1 OR (""Works"".""Kind"" = 2 AND NOT EXISTS (SELECT 1 FROM ""Works"" AS ""AxisChapters"" WHERE ""AxisChapters"".""SeriesId"" = ""Works"".""SeriesId"" AND ""AxisChapters"".""Kind"" = 1)))";
    private const string _selectChaptersTemplate = "SELECT /**select**/ FROM \"Works\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectWorkFilesTemplate = "SELECT /**select**/ FROM \"WorkFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectQualityProfilesTemplate = "SELECT /**select**/ FROM \"QualityProfiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectTagsTemplate = "SELECT /**select**/ FROM \"Tags\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

    private readonly IMainDatabase _database;

    public StatisticsRepository(IMainDatabase database)
    {
        _database = database;
    }

    public LibraryStatistics GetLibraryStatistics(StatisticsFilter filter = null)
    {
        var currentDate = DateTime.UtcNow;
        var seriesFilter = BuildSeriesFilter(filter);

        var seriesCounts = QuerySingle<SeriesCounts>(SeriesBuilder(seriesFilter), _selectSeriesTemplate);
        var completedSeriesCounts = QueryGrouped<CompletedSeriesCounts>(
            CompletedSeriesBuilder(currentDate, seriesFilter),
            _selectChaptersTemplate,
            @"COALESCE(SUM(CASE WHEN ""ChapterCount"" > 0 AND ""ChapterCount"" = ""WorkFileCount"" THEN 1 ELSE 0 END), 0) AS CompletedSeriesCount");
        var volumeCounts = QueryGrouped<VolumeCounts>(
            VolumesBuilder(currentDate, seriesFilter),
            _selectChaptersTemplate,
            @"COUNT(*) AS VolumeCount, COALESCE(SUM(CASE WHEN ""ChapterCount"" > 0 AND ""ChapterCount"" = ""WorkFileCount"" THEN 1 ELSE 0 END), 0) AS CompletedVolumeCount");
        var chapterCounts = QuerySingle<ChapterCounts>(ChaptersBuilder(currentDate, seriesFilter), _selectChaptersTemplate);
        var workFileCounts = QuerySingle<WorkFileCounts>(WorkFilesBuilder(seriesFilter), _selectWorkFilesTemplate);
        var qualityProfileCounts = Query<QualityProfileCounts>(QualityProfilesBuilder(seriesFilter), _selectQualityProfilesTemplate);
        var qualityProfileFileCounts = Query<QualityProfileFileCounts>(WorkFilesPerProfileBuilder(seriesFilter), _selectWorkFilesTemplate);
        var qualityCounts = Query<QualityCounts>(WorkFilesPerQualityBuilder(seriesFilter), _selectWorkFilesTemplate);
        var tagCounts = Query<TagCounts>(TagsBuilder(seriesFilter), _selectTagsTemplate);
        var tagFileCounts = Query<TagFileCounts>(WorkFilesPerTagBuilder(seriesFilter), _selectWorkFilesTemplate);

        return new LibraryStatistics
        {
            SeriesCount = seriesCounts.SeriesCount,
            MonitoredSeriesCount = seriesCounts.MonitoredSeriesCount,
            CompletedSeriesCount = completedSeriesCounts.CompletedSeriesCount,
            OngoingSeriesCount = seriesCounts.OngoingSeriesCount,
            CompletedPublicationSeriesCount = seriesCounts.CompletedPublicationSeriesCount,
            CancelledSeriesCount = seriesCounts.CancelledSeriesCount,
            HiatusSeriesCount = seriesCounts.HiatusSeriesCount,
            UpcomingSeriesCount = seriesCounts.UpcomingSeriesCount,
            DeletedSeriesCount = seriesCounts.DeletedSeriesCount,
            UnknownStatusSeriesCount = seriesCounts.UnknownStatusSeriesCount,
            UnknownSeriesCount = seriesCounts.UnknownSeriesCount,
            MangaSeriesCount = seriesCounts.MangaSeriesCount,
            ManhwaSeriesCount = seriesCounts.ManhwaSeriesCount,
            ManhuaSeriesCount = seriesCounts.ManhuaSeriesCount,
            ComicSeriesCount = seriesCounts.ComicSeriesCount,
            DoujinshiSeriesCount = seriesCounts.DoujinshiSeriesCount,
            OneShotSeriesCount = seriesCounts.OneShotSeriesCount,
            NovelSeriesCount = seriesCounts.NovelSeriesCount,
            VolumeCount = volumeCounts.VolumeCount,
            CompletedVolumeCount = volumeCounts.CompletedVolumeCount,
            TotalChapterCount = chapterCounts.TotalChapterCount,
            MonitoredChapterCount = chapterCounts.MonitoredChapterCount,
            DownloadedChapterCount = chapterCounts.DownloadedChapterCount,
            MissingChapterCount = chapterCounts.MissingChapterCount,
            UnreleasedChapterCount = chapterCounts.UnreleasedChapterCount,
            WorkFileCount = workFileCounts.WorkFileCount,
            SizeOnDisk = workFileCounts.SizeOnDisk,
            QualityProfileStatistics = MapQualityProfileStatistics(qualityProfileCounts, qualityProfileFileCounts),
            QualityStatistics = MapQualityStatistics(qualityCounts),
            TagStatistics = MapTagStatistics(tagCounts, tagFileCounts)
        };
    }

    private SeriesFilter BuildSeriesFilter(StatisticsFilter filter)
    {
        if (filter == null)
        {
            return null;
        }

        var conditions = new List<string>();
        var parameters = new DynamicParameters();

        if (filter.RootFolderPaths?.Count > 0)
        {
            var pathConditions = new List<string>();

            for (var i = 0; i < filter.RootFolderPaths.Count; i++)
            {
                // Ensure a trailing separator so '/tv' doesn't match series under '/tv2'
                var path = filter.RootFolderPaths[i];
                var separator = path.Contains('\\') ? '\\' : '/';
                var pathPrefix = path.TrimEnd('/', '\\') + separator;

                // SUBSTR instead of LIKE so characters in the path aren't treated as wildcards
                pathConditions.Add($@"SUBSTR(""Series"".""Path"", 1, @pathPrefixLength{i}) = @pathPrefix{i}");
                parameters.Add($"pathPrefix{i}", pathPrefix, null);
                parameters.Add($"pathPrefixLength{i}", pathPrefix.Length, null);
            }

            conditions.Add(BuildConditionGroup(pathConditions, filter.RootFolderPathsNot));
        }

        if (filter.TagIds?.Count > 0)
        {
            var tagConditions = new List<string>();

            for (var i = 0; i < filter.TagIds.Count; i++)
            {
                tagConditions.Add(SeriesHasTagExpression($"@tagIdFilter{i}"));
                parameters.Add($"tagIdFilter{i}", filter.TagIds[i], null);
            }

            conditions.Add(BuildConditionGroup(tagConditions, filter.TagIdsNot));
        }

        if (filter.QualityProfileIds?.Count > 0)
        {
            var profileConditions = new List<string>();

            for (var i = 0; i < filter.QualityProfileIds.Count; i++)
            {
                profileConditions.Add($@"""Series"".""QualityProfileId"" = @qualityProfileIdFilter{i}");
                parameters.Add($"qualityProfileIdFilter{i}", filter.QualityProfileIds[i], null);
            }

            conditions.Add(BuildConditionGroup(profileConditions, filter.QualityProfileIdsNot));
        }

        if (filter.Monitored.HasValue)
        {
            conditions.Add(@"""Series"".""Monitored"" = @monitoredFilter");
            parameters.Add("monitoredFilter", filter.Monitored.Value, null);
        }

        if (filter.SeriesTypes?.Count > 0)
        {
            var seriesTypeConditions = new List<string>();

            for (var i = 0; i < filter.SeriesTypes.Count; i++)
            {
                seriesTypeConditions.Add($@"""Series"".""SeriesType"" = @seriesTypeFilter{i}");
                parameters.Add($"seriesTypeFilter{i}", (int)filter.SeriesTypes[i], null);
            }

            conditions.Add(BuildConditionGroup(seriesTypeConditions, filter.SeriesTypesNot));
        }

        if (conditions.Count == 0)
        {
            return null;
        }

        return new SeriesFilter
        {
            Condition = string.Join(" AND ", conditions),
            Parameters = parameters
        };
    }

    private static string BuildConditionGroup(List<string> conditions, bool negate)
    {
        var group = $"({string.Join(" OR ", conditions)})";

        return negate ? $"NOT {group}" : group;
    }

    private static List<QualityProfileStatistics> MapQualityProfileStatistics(List<QualityProfileCounts> profileCounts, List<QualityProfileFileCounts> fileCounts)
    {
        var fileCountsByProfile = fileCounts.ToDictionary(f => f.QualityProfileId);

        return profileCounts.Select(p =>
        {
            var files = fileCountsByProfile.GetValueOrDefault(p.QualityProfileId);

            return new QualityProfileStatistics
            {
                QualityProfileId = p.QualityProfileId,
                Name = p.Name,
                SeriesCount = p.SeriesCount,
                WorkFileCount = files?.WorkFileCount ?? 0,
                SizeOnDisk = files?.SizeOnDisk ?? 0
            };
        }).ToList();
    }

    private static List<TagStatistics> MapTagStatistics(List<TagCounts> tagCounts, List<TagFileCounts> fileCounts)
    {
        var fileCountsByTag = fileCounts.ToDictionary(f => f.TagId);

        return tagCounts.Select(t =>
        {
            var files = fileCountsByTag.GetValueOrDefault(t.TagId);

            return new TagStatistics
            {
                TagId = t.TagId,
                Label = t.Label,
                SeriesCount = t.SeriesCount,
                WorkFileCount = files?.WorkFileCount ?? 0,
                SizeOnDisk = files?.SizeOnDisk ?? 0
            };
        }).ToList();
    }

    private static List<QualityStatistics> MapQualityStatistics(List<QualityCounts> qualityCounts)
    {
        return qualityCounts.OrderBy(q => q.QualityId)
                            .Select(q => new QualityStatistics
                            {
                                Quality = Quality.FindById(q.QualityId),
                                WorkFileCount = q.WorkFileCount,
                                SizeOnDisk = q.SizeOnDisk
                            })
                            .ToList();
    }

    private T QuerySingle<T>(SqlBuilder builder, string template)
    {
        return Query<T>(builder, template).Single();
    }

    private List<T> Query<T>(SqlBuilder builder, string template)
    {
        var sql = builder.AddTemplate(template).LogQuery();

        using var conn = _database.OpenConnection();

        return conn.Query<T>(sql.RawSql, sql.Parameters).ToList();
    }

    private T QueryGrouped<T>(SqlBuilder builder, string template, string outerSelect)
    {
        var sql = builder.AddTemplate(template).LogQuery();
        var wrappedSql = $"SELECT {outerSelect} FROM ({sql.RawSql}) AS \"Grouped\"";

        using var conn = _database.OpenConnection();

        return conn.Query<T>(wrappedSql, sql.Parameters).Single();
    }

    // Per-group sums matching the series statistics ChapterCount semantics
    private SqlBuilder ChapterProgressBuilder(DateTime currentDate)
    {
        var parameters = new DynamicParameters();
        parameters.Add("currentDate", currentDate, null);

        var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

        return new SqlBuilder(_database.DatabaseType)
            .Select($@"SUM(CASE WHEN (""Works"".""Monitored"" = {trueIndicator} AND ""Works"".""ReleaseDateUtc"" <= @currentDate) OR ""Works"".""FileState"" IN (1, 2) THEN 1 ELSE 0 END) AS ""ChapterCount"",
                         SUM(CASE WHEN ""Works"".""FileState"" IN (1, 2) THEN 1 ELSE 0 END) AS ""WorkFileCount""",
                parameters)
            .Where(_axisWorksCondition);
    }

    private SqlBuilder CompletedSeriesBuilder(DateTime currentDate, SeriesFilter seriesFilter)
    {
        var builder = ChapterProgressBuilder(currentDate)
            .GroupBy(@"""Works"".""SeriesId""");

        if (seriesFilter != null)
        {
            builder.Join<Work, Series>((e, s) => e.SeriesId == s.Id)
                   .Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder VolumesBuilder(DateTime currentDate, SeriesFilter seriesFilter)
    {
        var builder = ChapterProgressBuilder(currentDate)
            .Where(@"""Works"".""VolumeNumber"" > 0")
            .GroupBy(@"""Works"".""SeriesId"", ""Works"".""VolumeNumber""");

        if (seriesFilter != null)
        {
            builder.Join<Work, Series>((e, s) => e.SeriesId == s.Id)
                   .Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder SeriesBuilder(SeriesFilter seriesFilter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("ongoing", (int)SeriesStatusType.Ongoing, null);
        parameters.Add("completed", (int)SeriesStatusType.Completed, null);
        parameters.Add("cancelled", (int)SeriesStatusType.Cancelled, null);
        parameters.Add("hiatus", (int)SeriesStatusType.Hiatus, null);
        parameters.Add("upcoming", (int)SeriesStatusType.Upcoming, null);
        parameters.Add("deleted", (int)SeriesStatusType.Deleted, null);
        parameters.Add("unknownStatus", (int)SeriesStatusType.Unknown, null);
        parameters.Add("unknownType", (int)SeriesType.Unknown, null);
        parameters.Add("manga", (int)SeriesType.Manga, null);
        parameters.Add("manhwa", (int)SeriesType.Manhwa, null);
        parameters.Add("manhua", (int)SeriesType.Manhua, null);
        parameters.Add("comic", (int)SeriesType.Comic, null);
        parameters.Add("doujinshi", (int)SeriesType.Doujinshi, null);
        parameters.Add("oneShot", (int)SeriesType.OneShot, null);
        parameters.Add("novel", (int)SeriesType.Novel, null);

        var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"COUNT(*) AS SeriesCount,
                         COALESCE(SUM(CASE WHEN ""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END), 0) AS MonitoredSeriesCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @ongoing THEN 1 ELSE 0 END), 0) AS OngoingSeriesCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @completed THEN 1 ELSE 0 END), 0) AS CompletedPublicationSeriesCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @cancelled THEN 1 ELSE 0 END), 0) AS CancelledSeriesCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @hiatus THEN 1 ELSE 0 END), 0) AS HiatusSeriesCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @upcoming THEN 1 ELSE 0 END), 0) AS UpcomingSeriesCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @deleted THEN 1 ELSE 0 END), 0) AS DeletedSeriesCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @unknownStatus THEN 1 ELSE 0 END), 0) AS UnknownStatusSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @unknownType THEN 1 ELSE 0 END), 0) AS UnknownSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @manga THEN 1 ELSE 0 END), 0) AS MangaSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @manhwa THEN 1 ELSE 0 END), 0) AS ManhwaSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @manhua THEN 1 ELSE 0 END), 0) AS ManhuaSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @comic THEN 1 ELSE 0 END), 0) AS ComicSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @doujinshi THEN 1 ELSE 0 END), 0) AS DoujinshiSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @oneShot THEN 1 ELSE 0 END), 0) AS OneShotSeriesCount,
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @novel THEN 1 ELSE 0 END), 0) AS NovelSeriesCount",
                parameters);

        if (seriesFilter != null)
        {
            builder.Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder ChaptersBuilder(DateTime currentDate, SeriesFilter seriesFilter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("currentDate", currentDate, null);

        var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"COUNT(*) AS TotalChapterCount,
                         COALESCE(SUM(CASE WHEN ""Works"".""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END), 0) AS MonitoredChapterCount,
                         COALESCE(SUM(CASE WHEN ""Works"".""FileState"" IN (1, 2) THEN 1 ELSE 0 END), 0) AS DownloadedChapterCount,
                         COALESCE(SUM(CASE WHEN ""Works"".""FileState"" NOT IN (1, 2) AND ""Works"".""Monitored"" = {trueIndicator} AND ""Series"".""Monitored"" = {trueIndicator} AND ""Works"".""ReleaseDateUtc"" <= @currentDate THEN 1 ELSE 0 END), 0) AS MissingChapterCount,
                         COALESCE(SUM(CASE WHEN ""Works"".""FileState"" NOT IN (1, 2) AND (""Works"".""ReleaseDateUtc"" IS NULL OR ""Works"".""ReleaseDateUtc"" > @currentDate) THEN 1 ELSE 0 END), 0) AS UnreleasedChapterCount",
                parameters)
            .Join<Work, Series>((e, s) => e.SeriesId == s.Id)
            .Where(_axisWorksCondition);

        if (seriesFilter != null)
        {
            builder.Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder WorkFilesBuilder(SeriesFilter seriesFilter)
    {
        var builder = new SqlBuilder(_database.DatabaseType)
            .Select(@"COUNT(*) AS WorkFileCount,
                        COALESCE(SUM(COALESCE(""WorkFiles"".""Size"", 0)), 0) AS SizeOnDisk");

        if (seriesFilter != null)
        {
            builder.Join<WorkFile, Series>((f, s) => f.SeriesId == s.Id)
                   .Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder QualityProfilesBuilder(SeriesFilter seriesFilter)
    {
        // Filtering in the join keeps profiles without matching series in the results
        var seriesJoin = @"""Series"" ON ""Series"".""QualityProfileId"" = ""QualityProfiles"".""Id""";

        if (seriesFilter != null)
        {
            seriesJoin += $" AND {seriesFilter.Condition}";
        }

        return new SqlBuilder(_database.DatabaseType)
            .Select(@"""QualityProfiles"".""Id"" AS QualityProfileId,
                        ""QualityProfiles"".""Name"" AS Name,
                        COUNT(""Series"".""Id"") AS SeriesCount")
            .LeftJoin(seriesJoin, seriesFilter?.Parameters)
            .GroupBy(@"""QualityProfiles"".""Id"", ""QualityProfiles"".""Name""")
            .OrderBy(@"""QualityProfiles"".""Name""");
    }

    private SqlBuilder WorkFilesPerProfileBuilder(SeriesFilter seriesFilter)
    {
        var builder = new SqlBuilder(_database.DatabaseType)
            .Select(@"""Series"".""QualityProfileId"" AS QualityProfileId,
                        COUNT(*) AS WorkFileCount,
                        COALESCE(SUM(COALESCE(""WorkFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .Join<WorkFile, Series>((f, s) => f.SeriesId == s.Id)
            .GroupBy(@"""Series"".""QualityProfileId""");

        if (seriesFilter != null)
        {
            builder.Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private string SeriesHasTagExpression(string tagId)
    {
        return _database.DatabaseType == DatabaseType.PostgreSQL
            ? $@"COALESCE(""Series"".""Tags"", '[]')::jsonb @> jsonb_build_array({tagId})"
            : $@"EXISTS (SELECT 1 FROM json_each(COALESCE(""Series"".""Tags"", '[]')) AS ""seriesTag"" WHERE ""seriesTag"".""value"" = {tagId})";
    }

    private SqlBuilder TagsBuilder(SeriesFilter seriesFilter)
    {
        // Filtering in the join keeps tags without matching series in the results
        var seriesJoin = $@"""Series"" ON {SeriesHasTagExpression(@"""Tags"".""Id""")}";

        if (seriesFilter != null)
        {
            seriesJoin += $" AND {seriesFilter.Condition}";
        }

        return new SqlBuilder(_database.DatabaseType)
            .Select(@"""Tags"".""Id"" AS TagId,
                        ""Tags"".""Label"" AS Label,
                        COUNT(""Series"".""Id"") AS SeriesCount")
            .LeftJoin(seriesJoin, seriesFilter?.Parameters)
            .GroupBy(@"""Tags"".""Id"", ""Tags"".""Label""")
            .OrderBy(@"""Tags"".""Label""");
    }

    private SqlBuilder WorkFilesPerTagBuilder(SeriesFilter seriesFilter)
    {
        var builder = new SqlBuilder(_database.DatabaseType)
            .Select(@"""Tags"".""Id"" AS TagId,
                        COUNT(*) AS WorkFileCount,
                        COALESCE(SUM(COALESCE(""WorkFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .Join<WorkFile, Series>((f, s) => f.SeriesId == s.Id)
            .Join($@"""Tags"" ON {SeriesHasTagExpression(@"""Tags"".""Id""")}")
            .GroupBy(@"""Tags"".""Id""");

        if (seriesFilter != null)
        {
            builder.Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder WorkFilesPerQualityBuilder(SeriesFilter seriesFilter)
    {
        var qualityExpression = _database.DatabaseType == DatabaseType.PostgreSQL
            ? @"(""WorkFiles"".""Quality""::json->>'quality')::int"
            : @"CAST(JSON_EXTRACT(""WorkFiles"".""Quality"", '$.quality') AS INTEGER)";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"{qualityExpression} AS QualityId,
                        COUNT(*) AS WorkFileCount,
                        COALESCE(SUM(COALESCE(""WorkFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .GroupBy(qualityExpression);

        if (seriesFilter != null)
        {
            builder.Join<WorkFile, Series>((f, s) => f.SeriesId == s.Id)
                   .Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private class SeriesFilter
    {
        public string Condition { get; set; }
        public DynamicParameters Parameters { get; set; }
    }

    private class SeriesCounts
    {
        public int SeriesCount { get; set; }
        public int MonitoredSeriesCount { get; set; }
        public int OngoingSeriesCount { get; set; }
        public int CompletedPublicationSeriesCount { get; set; }
        public int CancelledSeriesCount { get; set; }
        public int HiatusSeriesCount { get; set; }
        public int UpcomingSeriesCount { get; set; }
        public int DeletedSeriesCount { get; set; }
        public int UnknownStatusSeriesCount { get; set; }
        public int UnknownSeriesCount { get; set; }
        public int MangaSeriesCount { get; set; }
        public int ManhwaSeriesCount { get; set; }
        public int ManhuaSeriesCount { get; set; }
        public int ComicSeriesCount { get; set; }
        public int DoujinshiSeriesCount { get; set; }
        public int OneShotSeriesCount { get; set; }
        public int NovelSeriesCount { get; set; }
    }

    private class CompletedSeriesCounts
    {
        public int CompletedSeriesCount { get; set; }
    }

    private class VolumeCounts
    {
        public int VolumeCount { get; set; }
        public int CompletedVolumeCount { get; set; }
    }

    private class ChapterCounts
    {
        public int TotalChapterCount { get; set; }
        public int MonitoredChapterCount { get; set; }
        public int DownloadedChapterCount { get; set; }
        public int MissingChapterCount { get; set; }
        public int UnreleasedChapterCount { get; set; }
    }

    private class WorkFileCounts
    {
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class QualityProfileCounts
    {
        public int QualityProfileId { get; set; }
        public string Name { get; set; }
        public int SeriesCount { get; set; }
    }

    private class QualityProfileFileCounts
    {
        public int QualityProfileId { get; set; }
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class QualityCounts
    {
        public int QualityId { get; set; }
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class TagCounts
    {
        public int TagId { get; set; }
        public string Label { get; set; }
        public int SeriesCount { get; set; }
    }

    private class TagFileCounts
    {
        public int TagId { get; set; }
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }
}
