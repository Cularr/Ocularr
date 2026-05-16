using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IWorkFileRepository : IBasicRepository<WorkFile>
    {
        List<WorkFile> GetFilesBySeries(int seriesId);
        List<WorkFile> GetFilesByWork(int workId);
    }

    public class WorkFileRepository : BasicRepository<WorkFile>, IWorkFileRepository
    {
        public WorkFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkFile> GetFilesBySeries(int seriesId)
        {
            return Query(f => f.SeriesId == seriesId).ToList();
        }

        public List<WorkFile> GetFilesByWork(int workId)
        {
            return Query(Builder().Join<WorkFile, WorkFileWork>((f, l) => f.Id == l.WorkFileId)
                                  .Where<WorkFileWork>(l => l.WorkId == workId));
        }
    }
}
