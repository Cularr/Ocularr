using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.History
{
    public interface IHistoryRepository : IBasicRepository<WorkHistory>
    {
        WorkHistory MostRecentForWork(int workId);
        List<WorkHistory> FindByWorkId(int workId);
        List<ImportedGrab> FindImportedGrabs(int workId);
        WorkHistory MostRecentForDownloadId(string downloadId);
        List<WorkHistory> FindByDownloadId(string downloadId);
        List<WorkHistory> GetBySeries(int seriesId, WorkHistoryEventType? eventType);
        List<WorkHistory> GetByVolume(int seriesId, int volumeWorkId, WorkHistoryEventType? eventType);
        List<WorkHistory> GetByYear(int seriesId, int year, WorkHistoryEventType? eventType);
        List<WorkHistory> GetByWork(int workId, WorkHistoryEventType? eventType);
        List<WorkHistory> FindDownloadHistory(int idSeriesId, QualityModel quality);
        void DeleteForSeries(List<int> seriesIds);
        List<WorkHistory> Since(DateTime date, WorkHistoryEventType? eventType);
        PagingSpec<WorkHistory> GetPaged(PagingSpec<WorkHistory> pagingSpec, int[] languages, int[] qualities);
    }

    public class HistoryRepository : BasicRepository<WorkHistory>, IHistoryRepository
    {
        public HistoryRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public WorkHistory MostRecentForWork(int workId)
        {
            return Query(h => h.WorkId == workId && h.EventType != WorkHistoryEventType.WorkFileRetagged).MaxBy(h => h.Date);
        }

        public List<WorkHistory> FindByWorkId(int workId)
        {
            return Query(h => h.WorkId == workId)
                        .OrderByDescending(h => h.Date)
                        .ToList();
        }

        public List<ImportedGrab> FindImportedGrabs(int workId)
        {
            var table = TableMapping.Mapper.TableNameMapping(typeof(WorkHistory));
            var sql = $"SELECT \"g\".*, \"i\".* FROM \"{table}\" AS \"g\" " +
                      $"INNER JOIN \"{table}\" AS \"i\" ON \"i\".\"Id\" = (SELECT \"n\".\"Id\" FROM \"{table}\" AS \"n\" WHERE \"n\".\"WorkId\" = \"g\".\"WorkId\" AND (\"n\".\"DownloadId\" = \"g\".\"DownloadId\" OR (\"n\".\"DownloadId\" IS NULL AND \"g\".\"DownloadId\" IS NULL)) AND \"n\".\"EventType\" = @Imported ORDER BY \"n\".\"Date\" DESC LIMIT 1) " +
                      "WHERE \"g\".\"WorkId\" = @WorkId AND \"g\".\"EventType\" = @Grabbed " +
                      "ORDER BY \"g\".\"Date\" DESC";

            return _database.Query<WorkHistory, WorkHistory, ImportedGrab>(
                sql,
                (grabbed, imported) => new ImportedGrab(grabbed, imported),
                new { WorkId = workId, Grabbed = (int)WorkHistoryEventType.Grabbed, Imported = (int)WorkHistoryEventType.DownloadFolderImported })
                .ToList();
        }

        public WorkHistory MostRecentForDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId).MaxBy(h => h.Date);
        }

        public List<WorkHistory> FindByDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId);
        }

        public List<WorkHistory> GetBySeries(int seriesId, WorkHistoryEventType? eventType)
        {
            var builder = Builder().Join<WorkHistory, Series>((h, a) => h.SeriesId == a.Id)
                                   .Join<WorkHistory, Work>((h, a) => h.WorkId == a.Id)
                                   .Where<WorkHistory>(h => h.SeriesId == seriesId);

            if (eventType.HasValue)
            {
                builder.Where<WorkHistory>(h => h.EventType == eventType);
            }

            return Query(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<WorkHistory> GetByVolume(int seriesId, int volumeWorkId, WorkHistoryEventType? eventType)
        {
            var volumeHistorySql = @"(""History"".""WorkId"" = @volumeWorkId
                OR ""History"".""WorkId"" IN (SELECT ""ChildWorkId"" FROM ""WorkBindings"" WHERE ""ParentWorkId"" = @volumeWorkId AND ""SeriesId"" = @seriesId)
                OR ""History"".""WorkId"" IN (SELECT ""Parts"".""ChildWorkId""
                    FROM ""WorkBindings"" AS ""Parts""
                    INNER JOIN ""WorkBindings"" AS ""Chapters"" ON ""Chapters"".""ChildWorkId"" = ""Parts"".""ParentWorkId"" AND ""Chapters"".""SeriesId"" = ""Parts"".""SeriesId""
                    WHERE ""Chapters"".""ParentWorkId"" = @volumeWorkId AND ""Parts"".""SeriesId"" = @seriesId))";

            var builder = Builder()
                .Join<WorkHistory, Work>((h, a) => h.WorkId == a.Id)
                .LeftJoin<WorkHistory, WorkLink>((h, l) => h.WorkId == l.WorkId && h.SeriesId == l.SeriesId)
                .Join<WorkHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Where<WorkHistory>(h => h.SeriesId == seriesId)
                .Where(volumeHistorySql, new { volumeWorkId, seriesId });

            if (eventType.HasValue)
            {
                builder.Where<WorkHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<WorkHistory, Work, WorkLink>(
                builder,
                (history, chapter, link) =>
                {
                    history.Work = WorkLink.Apply(chapter, link);
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<WorkHistory> GetByYear(int seriesId, int year, WorkHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<WorkHistory, Work>((h, a) => h.WorkId == a.Id)
                .Join<Work, WorkLink>((w, l) => w.Id == l.WorkId)
                .Join<WorkHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Where<WorkHistory>(h => h.SeriesId == seriesId)
                .Where<WorkLink>(l => l.SeriesId == seriesId)
                .Where<Work>(w => w.Kind == WorkKind.Magazine && w.InEdition == true && w.VolumeNumber == year);

            if (eventType.HasValue)
            {
                builder.Where<WorkHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<WorkHistory, Work, WorkLink>(
                builder,
                (history, chapter, link) =>
                {
                    history.Work = WorkLink.Apply(chapter, link);
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<WorkHistory> GetByWork(int workId, WorkHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<WorkHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Join<WorkHistory, Work>((h, a) => h.WorkId == a.Id)
                .LeftJoin<WorkHistory, WorkLink>((h, l) => h.WorkId == l.WorkId && h.SeriesId == l.SeriesId)
                .Where<WorkHistory>(h => h.WorkId == workId);

            if (eventType.HasValue)
            {
                builder.Where<WorkHistory>(h => h.EventType == eventType);
            }

            return PagedQuery(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<WorkHistory> FindDownloadHistory(int idSeriesId, QualityModel quality)
        {
            return Query(h =>
                 h.SeriesId == idSeriesId &&
                 h.Quality == quality &&
                 (h.EventType == WorkHistoryEventType.Grabbed ||
                 h.EventType == WorkHistoryEventType.DownloadFailed ||
                 h.EventType == WorkHistoryEventType.DownloadFolderImported))
                 .ToList();
        }

        public void DeleteForSeries(List<int> seriesIds)
        {
            Delete(c => seriesIds.Contains(c.SeriesId));
        }

        public List<WorkHistory> Since(DateTime date, WorkHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<WorkHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Join<WorkHistory, Work>((h, a) => h.WorkId == a.Id)
                .LeftJoin<WorkHistory, WorkLink>((h, l) => h.WorkId == l.WorkId && h.SeriesId == l.SeriesId)
                .Where<WorkHistory>(x => x.Date >= date);

            if (eventType.HasValue)
            {
                builder.Where<WorkHistory>(h => h.EventType == eventType);
            }

            return PagedQuery(builder).OrderBy(h => h.Date).ToList();
        }

        public PagingSpec<WorkHistory> GetPaged(PagingSpec<WorkHistory> pagingSpec, int[] languages, int[] qualities)
        {
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "COALESCE(\"r\".\"Score\", -1)" : null;

            pagingSpec.Records = GetPagedRecords(PagedBuilder(languages, qualities, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);
            pagingSpec.TotalRecords = GetPagedRecordCount(CountBuilder(languages, qualities).SelectCount(), pagingSpec);

            return pagingSpec;
        }

        private SqlBuilder CountBuilder(int[] languages, int[] qualities)
        {
            var builder = Builder()
                .Join<WorkHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Join<WorkHistory, Work>((h, a) => h.WorkId == a.Id);

            if (languages is { Length: > 0 })
            {
                builder.Where($"({BuildLanguageWhereClause(languages)})");
            }

            if (qualities is { Length: > 0 })
            {
                builder.Where($"({BuildQualityWhereClause(qualities)})");
            }

            return builder;
        }

        private SqlBuilder PagedBuilder(int[] languages, int[] qualities, bool joinQualityRanks)
        {
            var builder = CountBuilder(languages, qualities)
                .LeftJoin<WorkHistory, WorkLink>((h, l) => h.WorkId == l.WorkId && h.SeriesId == l.SeriesId);

            if (joinQualityRanks)
            {
                var qualityIdExpr = _database.DatabaseType == DatabaseType.PostgreSQL
                    ? "(\"History\".\"Quality\"::jsonb ->> 'quality')::int"
                    : "json_extract(\"History\".\"Quality\", '$.quality')";

                builder.LeftJoin(
                    $"\"QualityProfileQualityRanks\" AS \"r\" " +
                    $"ON \"r\".\"ProfileId\" = \"Series\".\"QualityProfileId\" " +
                    $"AND \"r\".\"QualityId\" = {qualityIdExpr}");
            }

            return builder;
        }

        protected override IEnumerable<WorkHistory> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<WorkHistory, Series, Work, WorkLink>(builder, (history, series, chapter, link) =>
            {
                history.Series = series;
                history.Work = WorkLink.Apply(chapter, link);
                return history;
            });

        private string BuildLanguageWhereClause(int[] languages)
        {
            var clauses = new List<string>();

            foreach (var language in languages)
            {
                // There are 4 different types of values we should see:
                // - Not the last value in the array
                // - When it's the last value in the array and on different OSes
                // - When it was converted from a single language

                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(WorkHistory))}\".\"Languages\" LIKE '[% {language},%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(WorkHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(13) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(WorkHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(10) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(WorkHistory))}\".\"Languages\" LIKE '[{language}]'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }

        private string BuildQualityWhereClause(int[] qualities)
        {
            var clauses = new List<string>();

            foreach (var quality in qualities)
            {
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(WorkHistory))}\".\"Quality\" LIKE '%_quality_: {quality},%'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }
    }
}
