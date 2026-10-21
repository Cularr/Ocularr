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
    public interface IHistoryRepository : IBasicRepository<ChapterHistory>
    {
        ChapterHistory MostRecentForWork(int workId);
        List<ChapterHistory> FindByWorkId(int workId);
        List<(ChapterHistory Grabbed, ChapterHistory Imported)> FindImportedGrabs(int workId);
        ChapterHistory MostRecentForDownloadId(string downloadId);
        List<ChapterHistory> FindByDownloadId(string downloadId);
        List<ChapterHistory> GetBySeries(int seriesId, ChapterHistoryEventType? eventType);
        List<ChapterHistory> GetByVolume(int seriesId, int volumeNumber, ChapterHistoryEventType? eventType);
        List<ChapterHistory> GetByWork(int workId, ChapterHistoryEventType? eventType);
        List<ChapterHistory> FindDownloadHistory(int idSeriesId, QualityModel quality);
        void DeleteForSeries(List<int> seriesIds);
        List<ChapterHistory> Since(DateTime date, ChapterHistoryEventType? eventType);
        PagingSpec<ChapterHistory> GetPaged(PagingSpec<ChapterHistory> pagingSpec, int[] languages, int[] qualities);
    }

    public class HistoryRepository : BasicRepository<ChapterHistory>, IHistoryRepository
    {
        public HistoryRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public ChapterHistory MostRecentForWork(int workId)
        {
            return Query(h => h.WorkId == workId).MaxBy(h => h.Date);
        }

        public List<ChapterHistory> FindByWorkId(int workId)
        {
            return Query(h => h.WorkId == workId)
                        .OrderByDescending(h => h.Date)
                        .ToList();
        }

        public List<(ChapterHistory Grabbed, ChapterHistory Imported)> FindImportedGrabs(int workId)
        {
            var table = TableMapping.Mapper.TableNameMapping(typeof(ChapterHistory));
            var sql = $"SELECT \"g\".*, \"i\".* FROM \"{table}\" AS \"g\" " +
                      $"INNER JOIN \"{table}\" AS \"i\" ON \"i\".\"Id\" = (SELECT \"n\".\"Id\" FROM \"{table}\" AS \"n\" WHERE \"n\".\"WorkId\" = \"g\".\"WorkId\" AND (\"n\".\"DownloadId\" = \"g\".\"DownloadId\" OR (\"n\".\"DownloadId\" IS NULL AND \"g\".\"DownloadId\" IS NULL)) AND \"n\".\"EventType\" = @Imported ORDER BY \"n\".\"Date\" DESC LIMIT 1) " +
                      "WHERE \"g\".\"WorkId\" = @WorkId AND \"g\".\"EventType\" = @Grabbed " +
                      "ORDER BY \"g\".\"Date\" DESC";

            return _database.Query<ChapterHistory, ChapterHistory, (ChapterHistory Grabbed, ChapterHistory Imported)>(
                sql,
                (grabbed, imported) => (grabbed, imported),
                new { WorkId = workId, Grabbed = (int)ChapterHistoryEventType.Grabbed, Imported = (int)ChapterHistoryEventType.DownloadFolderImported })
                .ToList();
        }

        public ChapterHistory MostRecentForDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId).MaxBy(h => h.Date);
        }

        public List<ChapterHistory> FindByDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId);
        }

        public List<ChapterHistory> GetBySeries(int seriesId, ChapterHistoryEventType? eventType)
        {
            var builder = Builder().Join<ChapterHistory, Series>((h, a) => h.SeriesId == a.Id)
                                   .Join<ChapterHistory, Work>((h, a) => h.WorkId == a.Id)
                                   .Where<ChapterHistory>(h => h.SeriesId == seriesId);

            if (eventType.HasValue)
            {
                builder.Where<ChapterHistory>(h => h.EventType == eventType);
            }

            return Query(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<ChapterHistory> GetByVolume(int seriesId, int volumeNumber, ChapterHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<ChapterHistory, Work>((h, a) => h.WorkId == a.Id)
                .Join<ChapterHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Where<ChapterHistory>(h => h.SeriesId == seriesId && h.Work.VolumeNumber == volumeNumber);

            if (eventType.HasValue)
            {
                builder.Where<ChapterHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<ChapterHistory, Work>(
                builder,
                (history, chapter) =>
                {
                    history.Work = chapter;
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<ChapterHistory> GetByWork(int workId, ChapterHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<ChapterHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Join<ChapterHistory, Work>((h, a) => h.WorkId == a.Id)
                .Where<ChapterHistory>(h => h.WorkId == workId);

            if (eventType.HasValue)
            {
                builder.Where<ChapterHistory>(h => h.EventType == eventType);
            }

            return Query(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<ChapterHistory> FindDownloadHistory(int idSeriesId, QualityModel quality)
        {
            return Query(h =>
                 h.SeriesId == idSeriesId &&
                 h.Quality == quality &&
                 (h.EventType == ChapterHistoryEventType.Grabbed ||
                 h.EventType == ChapterHistoryEventType.DownloadFailed ||
                 h.EventType == ChapterHistoryEventType.DownloadFolderImported))
                 .ToList();
        }

        public void DeleteForSeries(List<int> seriesIds)
        {
            Delete(c => seriesIds.Contains(c.SeriesId));
        }

        public List<ChapterHistory> Since(DateTime date, ChapterHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<ChapterHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Join<ChapterHistory, Work>((h, a) => h.WorkId == a.Id)
                .Where<ChapterHistory>(x => x.Date >= date);

            if (eventType.HasValue)
            {
                builder.Where<ChapterHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<ChapterHistory, Series, Work>(builder, (history, series, chapter) =>
            {
                history.Series = series;
                history.Work = chapter;
                return history;
            }).OrderBy(h => h.Date).ToList();
        }

        public PagingSpec<ChapterHistory> GetPaged(PagingSpec<ChapterHistory> pagingSpec, int[] languages, int[] qualities)
        {
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "COALESCE(\"r\".\"Score\", -1)" : null;

            pagingSpec.Records = GetPagedRecords(PagedBuilder(languages, qualities, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(ChapterHistory))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(PagedBuilder(languages, qualities, sortingByQuality).Select(typeof(ChapterHistory)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        private SqlBuilder PagedBuilder(int[] languages, int[] qualities, bool joinQualityRanks)
        {
            var builder = Builder()
                .Join<ChapterHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Join<ChapterHistory, Work>((h, a) => h.WorkId == a.Id);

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

        protected override IEnumerable<ChapterHistory> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<ChapterHistory, Series, Work>(builder, (history, series, chapter) =>
            {
                history.Series = series;
                history.Work = chapter;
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

                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ChapterHistory))}\".\"Languages\" LIKE '[% {language},%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ChapterHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(13) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ChapterHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(10) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ChapterHistory))}\".\"Languages\" LIKE '[{language}]'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }

        private string BuildQualityWhereClause(int[] qualities)
        {
            var clauses = new List<string>();

            foreach (var quality in qualities)
            {
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(ChapterHistory))}\".\"Quality\" LIKE '%_quality_: {quality},%'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }
    }
}
