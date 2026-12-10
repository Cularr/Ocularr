using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IWorkFileWorkRepository : IBasicRepository<WorkFileWork>
    {
        List<WorkFileWork> GetByWorkFileId(int workFileId);
        List<WorkFileWork> GetBySeriesIds(List<int> seriesIds);
        List<WorkFileWork> GetByWorkIds(List<int> workIds);
        void ReplaceLinks(List<WorkFileWork> removed, List<WorkFileWork> added);
        void DeleteByWorkFileId(int workFileId);
        void DeleteByWorkFileIds(List<int> workFileIds);
    }

    public class WorkFileWorkRepository : BasicRepository<WorkFileWork>, IWorkFileWorkRepository
    {
        public WorkFileWorkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkFileWork> GetByWorkFileId(int workFileId)
        {
            return Query(l => l.WorkFileId == workFileId);
        }

        public List<WorkFileWork> GetBySeriesIds(List<int> seriesIds)
        {
            return Query(Builder().Join<WorkFileWork, WorkFile>((l, f) => l.WorkFileId == f.Id)
                                  .Where<WorkFile>(f => seriesIds.Contains(f.SeriesId)));
        }

        public List<WorkFileWork> GetByWorkIds(List<int> workIds)
        {
            return Query(l => workIds.Contains(l.WorkId));
        }

        public void ReplaceLinks(List<WorkFileWork> removed, List<WorkFileWork> added)
        {
            var removedIds = removed.Select(l => l.Id).ToList();
            var sql = Builder().Where<WorkFileWork>(l => removedIds.Contains(l.Id)).AddDeleteTemplate(typeof(WorkFileWork));

            using (var conn = _database.OpenConnection())
            using (var transaction = conn.BeginTransaction())
            {
                conn.Execute(sql.RawSql, sql.Parameters, transaction);

                foreach (var link in added)
                {
                    Insert(conn, transaction, link);
                }

                transaction.Commit();
            }
        }

        public void DeleteByWorkFileId(int workFileId)
        {
            Delete(l => l.WorkFileId == workFileId);
        }

        public void DeleteByWorkFileIds(List<int> workFileIds)
        {
            Delete(l => workFileIds.Contains(l.WorkFileId));
        }
    }
}
