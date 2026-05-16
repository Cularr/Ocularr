using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IWorkFileWorkRepository : IBasicRepository<WorkFileWork>
    {
        List<WorkFileWork> GetByWorkFileId(int workFileId);
        void DeleteByWorkFileId(int workFileId);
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

        public void DeleteByWorkFileId(int workFileId)
        {
            Delete(l => l.WorkFileId == workFileId);
        }
    }
}
