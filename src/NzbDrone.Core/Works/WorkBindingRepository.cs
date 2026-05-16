using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkBindingRepository : IBasicRepository<WorkBinding>
    {
        List<WorkBinding> GetBySeriesId(int seriesId);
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

        public void DeleteBySeriesId(int seriesId)
        {
            Delete(x => x.SeriesId == seriesId);
        }
    }
}
