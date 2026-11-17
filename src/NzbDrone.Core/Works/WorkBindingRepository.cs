using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkBindingRepository : IBasicRepository<WorkBinding>
    {
        List<WorkBinding> GetBySeriesId(int seriesId);
        List<WorkBinding> GetBySeriesIds(List<int> seriesIds);
        List<WorkBinding> GetByChildWorkIds(List<int> ids);
        List<WorkBinding> GetByParentWorkIds(List<int> ids);
        void DeleteBySeriesId(int seriesId);
    }

    public class WorkBindingRepository : BasicRepository<WorkBinding>, IWorkBindingRepository
    {
        public WorkBindingRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkBinding> GetBySeriesId(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId);
        }

        public List<WorkBinding> GetBySeriesIds(List<int> seriesIds)
        {
            return Query(x => seriesIds.Contains(x.SeriesId));
        }

        public List<WorkBinding> GetByChildWorkIds(List<int> ids)
        {
            return Query(x => ids.Contains(x.ChildWorkId));
        }

        public List<WorkBinding> GetByParentWorkIds(List<int> ids)
        {
            return Query(x => ids.Contains(x.ParentWorkId));
        }

        public void DeleteBySeriesId(int seriesId)
        {
            Delete(x => x.SeriesId == seriesId);
        }
    }
}
