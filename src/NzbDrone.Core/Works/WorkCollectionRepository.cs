using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkCollectionRepository : IBasicRepository<WorkCollection>
    {
        List<WorkCollection> GetBySeriesId(int seriesId);
        List<WorkCollection> GetBySeriesIds(List<int> seriesIds);
        void DeleteBySeriesId(int seriesId);
    }

    public class WorkCollectionRepository : BasicRepository<WorkCollection>, IWorkCollectionRepository
    {
        public WorkCollectionRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkCollection> GetBySeriesId(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId);
        }

        public List<WorkCollection> GetBySeriesIds(List<int> seriesIds)
        {
            return Query(x => seriesIds.Contains(x.SeriesId));
        }

        public void DeleteBySeriesId(int seriesId)
        {
            Delete(x => x.SeriesId == seriesId);
        }
    }
}
