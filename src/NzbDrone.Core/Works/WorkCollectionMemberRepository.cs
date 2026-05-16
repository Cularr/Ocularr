using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkCollectionMemberRepository : IBasicRepository<WorkCollectionMember>
    {
        List<WorkCollectionMember> GetBySeriesId(int seriesId);
        void DeleteBySeriesId(int seriesId);
    }

    public class WorkCollectionMemberRepository : BasicRepository<WorkCollectionMember>, IWorkCollectionMemberRepository
    {
        public WorkCollectionMemberRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkCollectionMember> GetBySeriesId(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId);
        }

        public void DeleteBySeriesId(int seriesId)
        {
            Delete(x => x.SeriesId == seriesId);
        }
    }
}
