using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.History
{
    public interface IHistoryRepository : IBasicRepository<ChapterHistory>
    {
        ChapterHistory MostRecentForChapter(int chapterId);
        List<ChapterHistory> FindByChapterId(int chapterId);
        ChapterHistory MostRecentForDownloadId(string downloadId);
        List<ChapterHistory> FindByDownloadId(string downloadId);
        List<ChapterHistory> GetBySeries(int seriesId, ChapterHistoryEventType? eventType);
        List<ChapterHistory> GetByVolume(int seriesId, int volumeNumber, ChapterHistoryEventType? eventType);
        List<ChapterHistory> GetByChapter(int chapterId, ChapterHistoryEventType? eventType);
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

        public ChapterHistory MostRecentForChapter(int chapterId)
        {
            return Query(h => h.ChapterId == chapterId).MaxBy(h => h.Date);
        }

        public List<ChapterHistory> FindByChapterId(int chapterId)
        {
            return Query(h => h.ChapterId == chapterId)
                        .OrderByDescending(h => h.Date)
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
                                   .Join<ChapterHistory, Chapter>((h, a) => h.ChapterId == a.Id)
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
                .Join<ChapterHistory, Chapter>((h, a) => h.ChapterId == a.Id)
                .Join<ChapterHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Where<ChapterHistory>(h => h.SeriesId == seriesId && h.Chapter.VolumeNumber == volumeNumber);

            if (eventType.HasValue)
            {
                builder.Where<ChapterHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<ChapterHistory, Chapter>(
                builder,
                (history, chapter) =>
                {
                    history.Chapter = chapter;
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<ChapterHistory> GetByChapter(int chapterId, ChapterHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<ChapterHistory, Series>((h, a) => h.SeriesId == a.Id)
                .Join<ChapterHistory, Chapter>((h, a) => h.ChapterId == a.Id)
                .Where<ChapterHistory>(h => h.ChapterId == chapterId);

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
                .Join<ChapterHistory, Chapter>((h, a) => h.ChapterId == a.Id)
                .Where<ChapterHistory>(x => x.Date >= date);

            if (eventType.HasValue)
            {
                builder.Where<ChapterHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<ChapterHistory, Series, Chapter>(builder, (history, series, chapter) =>
            {
                history.Series = series;
                history.Chapter = chapter;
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
                .Join<ChapterHistory, Chapter>((h, a) => h.ChapterId == a.Id);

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
            _database.QueryJoined<ChapterHistory, Series, Chapter>(builder, (history, series, chapter) =>
            {
                history.Series = series;
                history.Chapter = chapter;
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
