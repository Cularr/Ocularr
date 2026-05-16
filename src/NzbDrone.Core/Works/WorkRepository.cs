using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkRepository : IBasicRepository<Work>
    {
        List<Work> GetBySeriesId(int seriesId);
        void DeleteBySeriesId(int seriesId);
    }

    public class WorkRepository : BasicRepository<Work>, IWorkRepository
    {
        public WorkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<Work> GetBySeriesId(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId);
        }

        public void DeleteBySeriesId(int seriesId)
        {
            Delete(x => x.SeriesId == seriesId);
        }
    }
}
