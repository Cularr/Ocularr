using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IWorkFileWorkRepository : IBasicRepository<WorkFileWork>
    {
        List<WorkFileWork> GetByWorkFileId(int workFileId);
        List<WorkFileWork> GetBySeriesIds(List<int> seriesIds);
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
