using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Works
{
    public interface IWorkRepository : IBasicRepository<Work>
    {
        List<Work> GetBySeriesId(int seriesId);
        List<Work> GetBySeriesIds(List<int> seriesIds);
        List<Work> GetByWorkFileId(int workFileId);
        PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null);
        PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, HashSet<int> seriesTags = null, List<int> quality = null);
        List<Work> WorksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        void DeleteBySeriesId(int seriesId);
    }

    public class WorkRepository : BasicRepository<Work>, IWorkRepository
    {
        public WorkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        protected override IEnumerable<Work> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<Work, Series>(builder, (work, series) =>
            {
                work.Series = series;
                return work;
            });

        public List<Work> GetBySeriesId(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId);
        }

        public List<Work> GetBySeriesIds(List<int> seriesIds)
        {
            return Query(x => seriesIds.Contains(x.SeriesId));
        }

        public List<Work> GetByWorkFileId(int workFileId)
        {
            return Query(Builder().Join<Work, WorkFileWork>((w, l) => w.Id == l.WorkId)
                                  .Where<WorkFileWork>(l => l.WorkFileId == workFileId));
        }

        public PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null)
        {
            var currentTime = DateTime.UtcNow;

            pagingSpec.Records = GetPagedRecords(WorksWithoutFilesBuilder(currentTime, includeSpecials, seriesTags), pagingSpec, PagedQuery);
            pagingSpec.TotalRecords = GetPagedRecordCount(WorksWithoutFilesBuilder(currentTime, includeSpecials, seriesTags).SelectCountDistinct<Work>(x => x.Id), pagingSpec);

            return pagingSpec;
        }

        public PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, HashSet<int> seriesTags = null, List<int> quality = null)
        {
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "MAX(COALESCE(\"r\".\"Score\", -1))" : null;

            pagingSpec.Records = GetPagedRecords(WorksWhereCutoffUnmetBuilder(qualitiesBelowCutoff, seriesTags, quality, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(Work))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(WorksWhereCutoffUnmetBuilder(qualitiesBelowCutoff, seriesTags, quality, sortingByQuality).Select(typeof(Work)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        public List<Work> WorksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials)
        {
            var builder = Builder().Where<Work>(w => w.ReleaseDateUtc >= startDate && w.ReleaseDateUtc <= endDate)
                .Where<Work>(w => w.InEdition == true);

            if (!includeSpecials)
            {
                builder = builder.Where<Work>(w => w.CountType != WorkCountType.Extra);
            }

            if (!includeUnmonitored)
            {
                builder = builder.Where<Work>(w => w.Monitored == true)
                    .Join<Work, Series>((l, r) => l.SeriesId == r.Id)
                    .Where<Series>(s => s.Monitored == true);
            }

            return Query(builder).Where(w => w.HasExactReleaseDate).ToList();
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var works = ids.Select(x => new Work { Id = x, Monitored = monitored }).ToList();
            SetFields(works, w => w.Monitored);
        }

        public void DeleteBySeriesId(int seriesId)
        {
            Delete(x => x.SeriesId == seriesId);
        }

        private SqlBuilder WorksWithoutFilesBuilder(DateTime currentTime, bool includeSpecials, HashSet<int> seriesTags)
        {
            var builder = Builder()
                .Join<Work, Series>((l, r) => l.SeriesId == r.Id)
                .Where<Work>(w => w.FileState == WorkFileState.Missing || (w.FileState == WorkFileState.Partial && w.Kind != WorkKind.Volume))
                .Where<Work>(w => w.InEdition == true && w.Kind != WorkKind.PartialChapter)
                .Where($"(\"Works\".\"ReleaseDateUtc\" IS NULL OR \"Works\".\"ReleaseDateUtc\" <= '{currentTime:yyyy-MM-dd HH:mm:ss}')");

            if (!includeSpecials)
            {
                builder = builder.Where<Work>(w => w.CountType != WorkCountType.Extra);
            }

            if (seriesTags is { Count: > 0 })
            {
                builder = builder.Where(BuildSeriesTagsWhereClause(seriesTags));
            }

            return builder;
        }

        private SqlBuilder WorksWhereCutoffUnmetBuilder(List<QualitiesBelowCutoff> qualitiesBelowCutoff, HashSet<int> seriesTags, List<int> qualities, bool joinQualityRanks)
        {
            var builder = Builder()
                .Join<Work, Series>((w, s) => w.SeriesId == s.Id)
                .Join<Work, WorkFileWork>((w, l) => w.Id == l.WorkId)
                .Join<WorkFileWork, WorkFile>((l, f) => l.WorkFileId == f.Id)
                .Where<Work>(w => w.InEdition == true)
                .Where(string.Format("({0})", BuildQualityCutoffWhereClause(qualitiesBelowCutoff)));

            if (seriesTags is { Count: > 0 })
            {
                builder = builder.Where(BuildSeriesTagsWhereClause(seriesTags));
            }

            if (qualities is { Count: > 0 })
            {
                builder = builder.Where(BuildQualityFilterWhereClause(qualities));
            }

            builder = builder
                .GroupBy<Work>(w => w.Id)
                .GroupBy<Series>(s => s.Id);

            if (joinQualityRanks)
            {
                var qualityIdExpr = _database.DatabaseType == DatabaseType.PostgreSQL
                    ? "(\"WorkFiles\".\"Quality\"::jsonb ->> 'quality')::int"
                    : "json_extract(\"WorkFiles\".\"Quality\", '$.quality')";

                builder.LeftJoin(
                    $"\"QualityProfileQualityRanks\" AS \"r\" " +
                    $"ON \"r\".\"ProfileId\" = \"Series\".\"QualityProfileId\" " +
                    $"AND \"r\".\"QualityId\" = {qualityIdExpr}");
            }

            return builder;
        }

        private static string BuildQualityCutoffWhereClause(List<QualitiesBelowCutoff> qualitiesBelowCutoff)
        {
            var clauses = new List<string>();

            foreach (var profile in qualitiesBelowCutoff)
            {
                foreach (var belowCutoff in profile.QualityIds)
                {
                    clauses.Add(string.Format("(\"Series\".\"QualityProfileId\" = {0} AND \"WorkFiles\".\"Quality\" LIKE '%_quality_: {1},%')", profile.ProfileId, belowCutoff));
                }
            }

            return string.Format("({0})", string.Join(" OR ", clauses));
        }

        private string BuildSeriesTagsWhereClause(HashSet<int> tagIds)
        {
            var ids = string.Join(",", tagIds);

            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                return string.Format("EXISTS (SELECT 1 FROM jsonb_array_elements_text(\"Series\".\"Tags\"::jsonb) AS elem WHERE elem::int IN ({0}))", ids);
            }

            return string.Format("EXISTS (SELECT 1 FROM json_each(\"Series\".\"Tags\") WHERE json_each.value IN ({0}))", ids);
        }

        private static string BuildQualityFilterWhereClause(List<int> qualityIds)
        {
            var clauses = qualityIds
                .Select(id => string.Format("\"WorkFiles\".\"Quality\" LIKE '%_quality_: {0},%'", id))
                .ToList();

            return string.Format("({0})", string.Join(" OR ", clauses));
        }
    }
}
