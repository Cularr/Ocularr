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
    private const string _selectChaptersTemplate = "SELECT /**select**/ FROM \"Works\" JOIN \"WorkLinks\" ON \"WorkLinks\".\"WorkId\" = \"Works\".\"Id\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectWorkFileWorksTemplate = "SELECT /**select**/ FROM \"WorkFileWorks\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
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
        var volumeCounts = QuerySingle<WorkKindCounts>(WorksBuilder(currentDate, seriesFilter, WorkKind.Volume), _selectChaptersTemplate);
        var chapterCounts = QuerySingle<WorkKindCounts>(WorksBuilder(currentDate, seriesFilter, WorkKind.Chapter), _selectChaptersTemplate);
        var magazineCounts = QuerySingle<WorkKindCounts>(WorksBuilder(currentDate, seriesFilter, WorkKind.Magazine), _selectChaptersTemplate);
        var workFileCounts = QuerySingle<WorkFileCounts>(WorkFilesBuilder(seriesFilter), _selectWorkFilesTemplate);
        var worksWithFilesCounts = QuerySingle<WorksWithFilesCounts>(WorksWithFilesBuilder(seriesFilter), _selectWorkFileWorksTemplate);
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
            MagazineSeriesCount = seriesCounts.MagazineSeriesCount,
            VolumeTotalCount = volumeCounts.TotalCount,
            VolumeMonitoredCount = volumeCounts.MonitoredCount,
            VolumeDownloadedCount = volumeCounts.DownloadedCount,
            VolumeMissingCount = volumeCounts.MissingCount,
            VolumeUnreleasedCount = volumeCounts.UnreleasedCount,
            ChapterTotalCount = chapterCounts.TotalCount,
            ChapterMonitoredCount = chapterCounts.MonitoredCount,
            ChapterDownloadedCount = chapterCounts.DownloadedCount,
            ChapterMissingCount = chapterCounts.MissingCount,
            ChapterUnreleasedCount = chapterCounts.UnreleasedCount,
            MagazineTotalCount = magazineCounts.TotalCount,
            MagazineMonitoredCount = magazineCounts.MonitoredCount,
            MagazineDownloadedCount = magazineCounts.DownloadedCount,
            MagazineMissingCount = magazineCounts.MissingCount,
            MagazineUnreleasedCount = magazineCounts.UnreleasedCount,
            WorkFileCount = workFileCounts.WorkFileCount,
            SizeOnDisk = workFileCounts.SizeOnDisk,
            VolumeFileCount = workFileCounts.VolumeFileCount,
            VolumeSizeOnDisk = workFileCounts.VolumeSizeOnDisk,
            ChapterFileCount = workFileCounts.ChapterFileCount,
            ChapterSizeOnDisk = workFileCounts.ChapterSizeOnDisk,
            VolumesWithFilesCount = worksWithFilesCounts.VolumesWithFilesCount,
            ChaptersWithFilesCount = worksWithFilesCounts.ChaptersWithFilesCount,
            MagazineFileCount = workFileCounts.MagazineFileCount,
            MagazineSizeOnDisk = workFileCounts.MagazineSizeOnDisk,
            MagazinesWithFilesCount = worksWithFilesCounts.MagazinesWithFilesCount,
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
            .Select($@"SUM(CASE WHEN (""WorkLinks"".""Monitored"" = {trueIndicator} AND (""Works"".""ReleaseDateUtc"" IS NULL OR ""Works"".""ReleaseDateUtc"" <= @currentDate)) OR ""Works"".""FileState"" IN (1, 2) THEN 1 ELSE 0 END) AS ""ChapterCount"",
                         SUM(CASE WHEN ""Works"".""FileState"" IN (1, 2) THEN 1 ELSE 0 END) AS ""WorkFileCount""",
                parameters)
            .Where(WorkAxisSql.Condition(_database.DatabaseType));
    }

    private SqlBuilder CompletedSeriesBuilder(DateTime currentDate, SeriesFilter seriesFilter)
    {
        var builder = ChapterProgressBuilder(currentDate)
            .GroupBy(@"""WorkLinks"".""SeriesId""");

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
        parameters.Add("magazine", (int)SeriesType.Magazine, null);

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
                         COALESCE(SUM(CASE WHEN ""SeriesType"" = @magazine THEN 1 ELSE 0 END), 0) AS MagazineSeriesCount",
                parameters);

        if (seriesFilter != null)
        {
            builder.Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder WorksBuilder(DateTime currentDate, SeriesFilter seriesFilter, WorkKind kind)
    {
        var parameters = new DynamicParameters();
        parameters.Add("currentDate", currentDate, null);
        parameters.Add("kind", (int)kind, null);

        var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"COUNT(DISTINCT ""Works"".""Id"") AS TotalCount,
                         COUNT(DISTINCT CASE WHEN ""WorkLinks"".""Monitored"" = {trueIndicator} THEN ""Works"".""Id"" END) AS MonitoredCount,
                         COUNT(DISTINCT CASE WHEN ""Works"".""FileState"" IN (1, 2) THEN ""Works"".""Id"" END) AS DownloadedCount,
                         COUNT(DISTINCT CASE WHEN ""Works"".""FileState"" NOT IN (1, 2) AND ""WorkLinks"".""Monitored"" = {trueIndicator} AND ""Series"".""Monitored"" = {trueIndicator} AND (""Works"".""ReleaseDateUtc"" IS NULL OR ""Works"".""ReleaseDateUtc"" <= @currentDate) THEN ""Works"".""Id"" END) AS MissingCount,
                         COUNT(DISTINCT CASE WHEN ""Works"".""FileState"" NOT IN (1, 2) AND ""Works"".""ReleaseDateUtc"" > @currentDate THEN ""Works"".""Id"" END) AS UnreleasedCount",
                parameters)
            .Join<Work, Series>((e, s) => e.SeriesId == s.Id)
            .Where($@"""Works"".""Kind"" = @kind AND ""WorkLinks"".""InEdition"" = {trueIndicator}");

        if (kind == WorkKind.Volume)
        {
            builder.Where(@"""WorkLinks"".""VolumeNumber"" > 0");
        }

        if (seriesFilter != null)
        {
            builder.Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private static string LinkedToKindSql(string fileIdColumn, WorkKind kind)
    {
        return $@"EXISTS (SELECT 1 FROM ""WorkFileWorks"" AS ""KindLinks"" INNER JOIN ""Works"" AS ""KindWorks"" ON ""KindWorks"".""Id"" = ""KindLinks"".""WorkId"" WHERE ""KindLinks"".""WorkFileId"" = {fileIdColumn} AND ""KindWorks"".""Kind"" = {(int)kind})";
    }

    private static string NotTwinSql(SeriesFilter seriesFilter, string sameGroup = null)
    {
        var twinSeries = seriesFilter == null ? string.Empty : $@" AND ""Twin"".""SeriesId"" IN (SELECT ""Series"".""Id"" FROM ""Series"" WHERE {seriesFilter.Condition})";

        if (sameGroup != null)
        {
            twinSeries += $@" AND ""Twin"".""SeriesId"" IN (SELECT ""TwinSeries"".""Id"" FROM ""Series"" AS ""TwinSeries"" WHERE {sameGroup})";
        }

        string SameWorks(string first, string second) => $@"NOT EXISTS (SELECT 1 FROM ""WorkFileWorks"" AS ""{first}Work"" WHERE ""{first}Work"".""WorkFileId"" = ""{first}"".""Id""
                        AND NOT EXISTS (SELECT 1 FROM ""WorkFileWorks"" AS ""{second}Work"" WHERE ""{second}Work"".""WorkFileId"" = ""{second}"".""Id"" AND ""{second}Work"".""WorkId"" = ""{first}Work"".""WorkId""))";

        return $@"NOT EXISTS (SELECT 1 FROM ""WorkFileWorks"" AS ""Own""
                        JOIN ""WorkFileWorks"" AS ""Shared"" ON ""Shared"".""WorkId"" = ""Own"".""WorkId""
                        JOIN ""WorkFiles"" AS ""Twin"" ON ""Twin"".""Id"" = ""Shared"".""WorkFileId""
                        WHERE ""Own"".""WorkFileId"" = ""WorkFiles"".""Id""
                        AND ""Twin"".""Id"" < ""WorkFiles"".""Id"" AND ""Twin"".""SeriesId"" <> ""WorkFiles"".""SeriesId""{twinSeries}
                        AND ""Twin"".""Size"" = ""WorkFiles"".""Size""
                        AND ""Twin"".""Quality"" = ""WorkFiles"".""Quality""
                        AND COALESCE(""Twin"".""ReleaseGroup"", '') = COALESCE(""WorkFiles"".""ReleaseGroup"", '')
                        AND COALESCE(""Twin"".""ReleaseHash"", '') = COALESCE(""WorkFiles"".""ReleaseHash"", '')
                        AND COALESCE(""Twin"".""SceneName"", '') = COALESCE(""WorkFiles"".""SceneName"", '')
                        AND COALESCE(""Twin"".""OriginalFilePath"", '') = COALESCE(""WorkFiles"".""OriginalFilePath"", '')
                        AND ""Twin"".""IsSplitPart"" = ""WorkFiles"".""IsSplitPart""
                        AND COALESCE(""Twin"".""SplitPart"", 0) = COALESCE(""WorkFiles"".""SplitPart"", 0)
                        AND {SameWorks("WorkFiles", "Twin")}
                        AND {SameWorks("Twin", "WorkFiles")})";
    }

    private SqlBuilder WorkFilesBuilder(SeriesFilter seriesFilter)
    {
        var volumeFile = LinkedToKindSql(@"""WorkFiles"".""Id""", WorkKind.Volume);
        var chapterFile = $@"NOT {volumeFile} AND ({LinkedToKindSql(@"""WorkFiles"".""Id""", WorkKind.Chapter)} OR {LinkedToKindSql(@"""WorkFiles"".""Id""", WorkKind.PartialChapter)})";
        var magazineFile = $"NOT {volumeFile} AND {LinkedToKindSql(@"""WorkFiles"".""Id""", WorkKind.Magazine)}";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"COUNT(*) AS WorkFileCount,
                        COALESCE(SUM(COALESCE(""WorkFiles"".""Size"", 0)), 0) AS SizeOnDisk,
                        COALESCE(SUM(CASE WHEN {volumeFile} THEN 1 ELSE 0 END), 0) AS VolumeFileCount,
                        COALESCE(SUM(CASE WHEN {volumeFile} THEN COALESCE(""WorkFiles"".""Size"", 0) ELSE 0 END), 0) AS VolumeSizeOnDisk,
                        COALESCE(SUM(CASE WHEN {chapterFile} THEN 1 ELSE 0 END), 0) AS ChapterFileCount,
                        COALESCE(SUM(CASE WHEN {chapterFile} THEN COALESCE(""WorkFiles"".""Size"", 0) ELSE 0 END), 0) AS ChapterSizeOnDisk,
                        COALESCE(SUM(CASE WHEN {magazineFile} THEN 1 ELSE 0 END), 0) AS MagazineFileCount,
                        COALESCE(SUM(CASE WHEN {magazineFile} THEN COALESCE(""WorkFiles"".""Size"", 0) ELSE 0 END), 0) AS MagazineSizeOnDisk")
            .Where(NotTwinSql(seriesFilter));

        if (seriesFilter != null)
        {
            builder.Join<WorkFile, Series>((f, s) => f.SeriesId == s.Id)
                   .Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder WorksWithFilesBuilder(SeriesFilter seriesFilter)
    {
        var volumeFile = LinkedToKindSql(@"""WorkFileWorks"".""WorkFileId""", WorkKind.Volume);
        var partParentSql = $@"(SELECT ""PartBindings"".""ParentWorkId""
                        FROM ""WorkBindings"" AS ""PartBindings""
                        INNER JOIN ""Works"" AS ""PartParents"" ON ""PartParents"".""Id"" = ""PartBindings"".""ParentWorkId""
                        WHERE ""PartBindings"".""ChildWorkId"" = ""Works"".""Id"" AND ""PartParents"".""Kind"" = {(int)WorkKind.Chapter}
                        LIMIT 1)";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"COUNT(DISTINCT CASE WHEN ""Works"".""Kind"" = {(int)WorkKind.Volume} THEN ""Works"".""Id"" END) AS VolumesWithFilesCount,
                        COUNT(DISTINCT CASE WHEN NOT {volumeFile} THEN CASE ""Works"".""Kind"" WHEN {(int)WorkKind.Chapter} THEN ""Works"".""Id"" WHEN {(int)WorkKind.PartialChapter} THEN {partParentSql} END END) AS ChaptersWithFilesCount,
                        COUNT(DISTINCT CASE WHEN ""Works"".""Kind"" = {(int)WorkKind.Magazine} AND NOT {volumeFile} THEN ""Works"".""Id"" END) AS MagazinesWithFilesCount")
            .Join<WorkFileWork, Work>((l, w) => l.WorkId == w.Id);

        if (seriesFilter != null)
        {
            builder.Join<Work, WorkLink>((w, l) => w.Id == l.WorkId)
                   .Join<Work, Series>((w, s) => w.SeriesId == s.Id)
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
            .Where(NotTwinSql(seriesFilter, @"""TwinSeries"".""QualityProfileId"" = ""Series"".""QualityProfileId"""))
            .GroupBy(@"""Series"".""QualityProfileId""");

        if (seriesFilter != null)
        {
            builder.Where(seriesFilter.Condition, seriesFilter.Parameters);
        }

        return builder;
    }

    private string SeriesHasTagExpression(string tagId, string series = "Series")
    {
        return _database.DatabaseType == DatabaseType.PostgreSQL
            ? $@"COALESCE(""{series}"".""Tags"", '[]')::jsonb @> jsonb_build_array({tagId})"
            : $@"EXISTS (SELECT 1 FROM json_each(COALESCE(""{series}"".""Tags"", '[]')) AS ""{series}Tag"" WHERE ""{series}Tag"".""value"" = {tagId})";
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
            .Where(NotTwinSql(seriesFilter, SeriesHasTagExpression(@"""Tags"".""Id""", "TwinSeries")))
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
            .Where(NotTwinSql(seriesFilter))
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
        public int MagazineSeriesCount { get; set; }
    }

    private class CompletedSeriesCounts
    {
        public int CompletedSeriesCount { get; set; }
    }

    private class WorkKindCounts
    {
        public int TotalCount { get; set; }
        public int MonitoredCount { get; set; }
        public int DownloadedCount { get; set; }
        public int MissingCount { get; set; }
        public int UnreleasedCount { get; set; }
    }

    private class WorkFileCounts
    {
        public int WorkFileCount { get; set; }
        public long SizeOnDisk { get; set; }
        public int VolumeFileCount { get; set; }
        public long VolumeSizeOnDisk { get; set; }
        public int ChapterFileCount { get; set; }
        public long ChapterSizeOnDisk { get; set; }
        public int MagazineFileCount { get; set; }
        public long MagazineSizeOnDisk { get; set; }
    }

    private class WorksWithFilesCounts
    {
        public int VolumesWithFilesCount { get; set; }
        public int ChaptersWithFilesCount { get; set; }
        public int MagazinesWithFilesCount { get; set; }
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
