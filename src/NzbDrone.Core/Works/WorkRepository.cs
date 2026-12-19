using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using Dapper;
using NzbDrone.Common.Extensions;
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
        List<Work> GetBySeriesIds(List<int> seriesIds, List<int> workIds = null);
        List<Work> GetBySeriesId(int seriesId, IEnumerable<int> workIds);
        List<Work> GetWorksByVolume(int seriesId, int volumeNumber);
        List<Work> GetYearWorks(int seriesId, int year);
        List<Work> WorksWithFiles(int seriesId);
        List<Work> GetByWorkFileId(int workFileId);
        List<Work> FindByForeignWorkIds(IEnumerable<Guid> foreignWorkIds);
        PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null);
        PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> seriesTags = null, List<int> quality = null);
        List<Work> WorksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials, bool includeAllEditions = false);
        void SetMonitored(int seriesId, IEnumerable<int> ids, bool monitored);
        void InsertLinks(IEnumerable<Work> works);
        void DeleteBySeriesId(int seriesId);
    }

    public class WorkRepository : BasicRepository<Work>, IWorkRepository
    {
        private static readonly string[] LinkColumns = TableMapping.Mapper.ColumnTableMap
            .Where(c => c.Key.Entity == typeof(Work) && c.Value == "WorkLinks" && c.Key.Member != nameof(Work.SeriesId))
            .Select(c => c.Key.Member)
            .ToArray();

        private readonly IWorkLinkRepository _workLinkRepository;

        public WorkRepository(IMainDatabase database, IEventAggregator eventAggregator, IWorkLinkRepository workLinkRepository)
            : base(database, eventAggregator)
        {
            _workLinkRepository = workLinkRepository;
        }

        protected override SqlBuilder Builder() => base.Builder()
            .Join($"\"WorkLinks\" ON \"WorkLinks\".\"Id\" = ({WorkOwner.FirstLinkSql()})");

        private SqlBuilder SeriesBuilder() => base.Builder().Join<Work, WorkLink>((w, l) => w.Id == l.WorkId);

        protected override List<Work> Query(SqlBuilder builder) => _database.QueryJoined<Work, WorkLink>(builder, WorkLink.Apply).ToList();

        protected override IEnumerable<Work> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<Work, WorkLink, Series>(builder, (work, link, series) =>
            {
                WorkLink.Apply(work, link);
                work.Series = series;
                return work;
            });

        public List<Work> GetBySeriesId(int seriesId)
        {
            return Query(SeriesBuilder().Where<WorkLink>(l => l.SeriesId == seriesId));
        }

        public List<Work> GetBySeriesId(int seriesId, IEnumerable<int> workIds)
        {
            var ids = workIds.Distinct().ToList();

            if (!ids.Any())
            {
                return new List<Work>();
            }

            var result = Query(SeriesBuilder().Where<WorkLink>(l => l.SeriesId == seriesId).Where<Work>(w => ids.Contains(w.Id)));

            if (result.Count != ids.Count)
            {
                throw new ApplicationException($"Expected query to return {ids.Count} rows but returned {result.Count}");
            }

            return result;
        }

        public List<Work> GetWorksByVolume(int seriesId, int volumeNumber)
        {
            return Query(SeriesBuilder().Where<WorkLink>(l => l.SeriesId == seriesId).Where<Work>(w => w.VolumeNumber == volumeNumber));
        }

        public List<Work> GetYearWorks(int seriesId, int year)
        {
            return Query(SeriesBuilder().Where<WorkLink>(l => l.SeriesId == seriesId).Where<Work>(w => w.Kind == WorkKind.Magazine && w.InEdition == true && w.VolumeNumber == year));
        }

        public List<Work> WorksWithFiles(int seriesId)
        {
            return Query(SeriesBuilder().Where<WorkLink>(l => l.SeriesId == seriesId).Where<Work>(w => w.FileState == WorkFileState.Direct || w.FileState == WorkFileState.Indirect));
        }

        public List<Work> GetBySeriesIds(List<int> seriesIds, List<int> workIds = null)
        {
            var builder = SeriesBuilder().Where<WorkLink>(l => seriesIds.Contains(l.SeriesId));

            return Query(workIds == null ? builder : builder.Where<Work>(w => workIds.Contains(w.Id)));
        }

        public List<Work> FindByForeignWorkIds(IEnumerable<Guid> foreignWorkIds)
        {
            var filter = _database.DatabaseType == DatabaseType.PostgreSQL ? "= ANY(@ids)" : "IN @ids";

            using (var conn = _database.OpenConnection())
            {
                return foreignWorkIds.Select(id => id.ToString())
                                     .Chunk(900)
                                     .SelectMany(ids => conn.Query<Work>($"SELECT * FROM \"Works\" WHERE \"ForeignWorkId\" {filter}", new { ids }))
                                     .ToList();
            }
        }

        public new Work Insert(Work model)
        {
            InsertMany(new[] { model });
            ModelCreated(model);

            return model;
        }

        public new void InsertMany(IList<Work> models)
        {
            if (models.Any(x => x.Id != 0))
            {
                throw new InvalidOperationException("Can't insert model with existing ID != 0");
            }

            using (var conn = _database.OpenConnection())
            using (var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                foreach (var model in models)
                {
                    Insert(conn, transaction, model);
                }

                InsertLinks(conn, transaction, models);

                transaction.Commit();
            }
        }

        public new Work Update(Work model)
        {
            base.Update(model);
            UpdateLinks(new[] { model }, LinkColumns);

            return model;
        }

        public new void UpdateMany(IList<Work> models)
        {
            base.UpdateMany(models);
            UpdateLinks(models, LinkColumns);
        }

        public new void SetFields(Work model, params Expression<Func<Work, object>>[] properties)
        {
            SetFields(new[] { model }, properties);
        }

        public new void SetFields(IList<Work> models, params Expression<Func<Work, object>>[] properties)
        {
            var linkFields = properties.Where(IsLinkField).ToArray();
            var workFields = properties.Except(linkFields).ToArray();

            if (workFields.Any())
            {
                base.SetFields(models, workFields);
            }

            if (linkFields.Any())
            {
                UpdateLinks(models, linkFields.Select(p => p.GetMemberName().Name).ToArray());
            }
        }

        public new void Delete(Work model)
        {
            DeleteMany(new List<Work> { model });
        }

        public new void DeleteMany(List<Work> models)
        {
            using (var conn = _database.OpenConnection())
            {
                conn.Execute("DELETE FROM \"WorkLinks\" WHERE \"SeriesId\" = @SeriesId AND \"WorkId\" = @Id", models);
            }

            DeleteUnlinked();
        }

        public void InsertLinks(IEnumerable<Work> works)
        {
            using (var conn = _database.OpenConnection())
            {
                InsertLinks(conn, null, works);
            }
        }

        private void InsertLinks(IDbConnection conn, IDbTransaction transaction, IEnumerable<Work> works)
        {
            _workLinkRepository.InsertMany(conn, transaction, works.Select(w => new WorkLink
            {
                SeriesId = w.SeriesId,
                WorkId = w.Id,
                Monitored = w.Monitored,
                VolumeNumber = w.VolumeNumber,
                AbsoluteNumber = w.AbsoluteNumber,
                InEdition = w.InEdition,
                InMonitoredEdition = w.InMonitoredEdition,
                LastSearchTime = w.LastSearchTime,
                Added = w.Added == default ? DateTime.UtcNow : w.Added
            }));
        }

        public List<Work> GetByWorkFileId(int workFileId)
        {
            return Query(base.Builder().Join<Work, WorkFileWork>((w, l) => w.Id == l.WorkId)
                                       .Join<WorkFileWork, WorkFile>((l, f) => l.WorkFileId == f.Id)
                                       .LeftJoin("\"WorkLinks\" ON \"WorkLinks\".\"WorkId\" = \"Works\".\"Id\" AND \"WorkLinks\".\"SeriesId\" = \"WorkFiles\".\"SeriesId\"")
                                       .Where<WorkFileWork>(l => l.WorkFileId == workFileId));
        }

        public PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec, bool includeSpecials, HashSet<int> seriesTags = null)
        {
            var currentTime = DateTime.UtcNow;

            pagingSpec.Records = GetPagedRecords(WorksWithoutFilesBuilder(currentTime, includeSpecials, seriesTags), pagingSpec, PagedQuery);
            pagingSpec.TotalRecords = GetPagedRecordCount(WorksWithoutFilesBuilder(currentTime, includeSpecials, seriesTags).SelectCountDistinct<WorkLink>(x => x.Id), pagingSpec);

            return pagingSpec;
        }

        public PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> seriesTags = null, List<int> quality = null)
        {
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "MAX(COALESCE(\"r\".\"Score\", -1))" : null;

            pagingSpec.Records = GetPagedRecords(WorksWhereCutoffUnmetBuilder(qualitiesBelowCutoff, includeSpecials, seriesTags, quality, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(Work))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(WorksWhereCutoffUnmetBuilder(qualitiesBelowCutoff, includeSpecials, seriesTags, quality, sortingByQuality).Select(typeof(Work)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        public List<Work> WorksBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials, bool includeAllEditions = false)
        {
            var builder = SeriesBuilder().Where<Work>(w => w.ReleaseDateUtc >= startDate && w.ReleaseDateUtc <= endDate)
                .Join<Work, Series>((l, r) => l.SeriesId == r.Id)
                .Where<Work>(w => includeAllEditions || w.InEdition == true || (w.InMonitoredEdition == true && w.Monitored == true)).Where($"NOT (\"Works\".\"Kind\" = {(int)WorkKind.Volume} AND EXISTS (SELECT 1 FROM \"WorkBindings\" INNER JOIN \"Works\" AS \"Issues\" ON \"Issues\".\"Id\" = \"WorkBindings\".\"ChildWorkId\" AND \"Issues\".\"Kind\" = {(int)WorkKind.Magazine} WHERE \"WorkBindings\".\"ParentWorkId\" = \"Works\".\"Id\"))");

            if (!includeSpecials)
            {
                builder = builder.Where<Work>(w => w.CountType != WorkCountType.Extra);
            }

            if (!includeUnmonitored)
            {
                builder = builder.Where<Work>(w => w.Monitored == true)
                    .Where<Work>(w => includeAllEditions || w.InMonitoredEdition == true);
            }

            return Query(builder).Where(w => w.HasExactReleaseDate).DistinctBy(w => new { w.Id, w.SeriesId }).ToList();
        }

        public void SetMonitored(int seriesId, IEnumerable<int> ids, bool monitored)
        {
            var works = ids.Select(x => new Work { Id = x, SeriesId = seriesId, Monitored = monitored }).ToList();
            UpdateLinks(works, new[] { nameof(Work.Monitored) });
        }

        public void DeleteBySeriesId(int seriesId)
        {
            using (var conn = _database.OpenConnection())
            {
                conn.Execute("DELETE FROM \"WorkLinks\" WHERE \"SeriesId\" = @seriesId", new { seriesId });
            }

            DeleteUnlinked();
        }

        private static bool IsLinkField(Expression<Func<Work, object>> property)
        {
            return TableMapping.Mapper.ColumnTableMapping(typeof(Work), property.GetMemberName().Name) == "WorkLinks";
        }

        private void UpdateLinks(IList<Work> works, string[] columns)
        {
            if (works.Empty() || columns.Empty())
            {
                return;
            }

            var set = string.Join(", ", columns.Select(c => $"\"{c}\" = @{c}"));

            using (var conn = _database.OpenConnection())
            using (var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                conn.Execute($"UPDATE \"WorkLinks\" SET {set} WHERE \"SeriesId\" = @SeriesId AND \"WorkId\" = @Id", works, transaction);
                transaction.Commit();
            }
        }

        private void DeleteUnlinked()
        {
            using (var conn = _database.OpenConnection())
            {
                conn.Execute("DELETE FROM \"Works\" WHERE \"Id\" NOT IN (SELECT \"WorkId\" FROM \"WorkLinks\")");
            }
        }

        private SqlBuilder WorksWithoutFilesBuilder(DateTime currentTime, bool includeSpecials, HashSet<int> seriesTags)
        {
            var builder = SeriesBuilder()
                .Join<Work, Series>((l, r) => l.SeriesId == r.Id)
                .Where<Work>(w => w.FileState == WorkFileState.Missing || (w.FileState == WorkFileState.Partial && w.Kind != WorkKind.Volume))
                .Where<Work>(w => (w.InEdition == true || (w.InMonitoredEdition == true && w.Monitored == true)) && w.Kind != WorkKind.PartialChapter)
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

        private SqlBuilder WorksWhereCutoffUnmetBuilder(List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> seriesTags, List<int> qualities, bool joinQualityRanks)
        {
            var builder = SeriesBuilder()
                .Join<Work, Series>((w, s) => w.SeriesId == s.Id)
                .Join<Work, WorkFileWork>((w, l) => w.Id == l.WorkId)
                .Join<WorkFileWork, WorkFile>((l, f) => l.WorkFileId == f.Id)
                .Where<Work>(w => w.InEdition == true || (w.InMonitoredEdition == true && w.Monitored == true))
                .Where("(\"WorkFiles\".\"SeriesId\" = \"WorkLinks\".\"SeriesId\" OR NOT EXISTS (SELECT 1 FROM \"WorkFileWorks\" AS \"OwnLink\" JOIN \"WorkFiles\" AS \"OwnFile\" ON \"OwnFile\".\"Id\" = \"OwnLink\".\"WorkFileId\" WHERE \"OwnLink\".\"WorkId\" = \"Works\".\"Id\" AND \"OwnFile\".\"SeriesId\" = \"WorkLinks\".\"SeriesId\"))")
                .Where(
                    string.Format("({0})",
                        BuildQualityCutoffWhereClause(qualitiesBelowCutoff)));

            if (!includeSpecials)
            {
                builder = builder.Where<Work>(w => w.CountType != WorkCountType.Extra);
            }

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
                .GroupBy<WorkLink>(l => l.Id)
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

        private string BuildQualityCutoffWhereClause(List<QualitiesBelowCutoff> qualitiesBelowCutoff)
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
                return string.Format(
                    "EXISTS (SELECT 1 FROM jsonb_array_elements_text(\"Series\".\"Tags\"::jsonb) AS elem WHERE elem::int IN ({0}))",
                    ids);
            }

            return string.Format(
                "EXISTS (SELECT 1 FROM json_each(\"Series\".\"Tags\") WHERE json_each.value IN ({0}))",
                ids);
        }

        private string BuildQualityFilterWhereClause(List<int> qualityIds)
        {
            var clauses = qualityIds
                .Select(id => string.Format("\"WorkFiles\".\"Quality\" LIKE '%_quality_: {0},%'", id))
                .ToList();

            return string.Format("({0})", string.Join(" OR ", clauses));
        }
    }
}
