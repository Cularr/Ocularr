using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkExternalLinkRepository : IBasicRepository<WorkExternalLink>
    {
        List<WorkExternalLink> GetByWorkIds(List<int> workIds);
        List<WorkExternalLink> FindByExternalId(string externalId);
        List<WorkExternalLink> FindByUrl(string url);
        List<int> FindWorkIdsByIsbn(string isbn);
    }

    public class WorkExternalLinkRepository : BasicRepository<WorkExternalLink>, IWorkExternalLinkRepository
    {
        public WorkExternalLinkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkExternalLink> GetByWorkIds(List<int> workIds)
        {
            return Query(l => workIds.Contains(l.WorkId));
        }

        public List<WorkExternalLink> FindByExternalId(string externalId)
        {
            return Query(l => l.ExternalId == externalId);
        }

        public List<WorkExternalLink> FindByUrl(string url)
        {
            return Query(l => l.Url == url);
        }

        public List<int> FindWorkIdsByIsbn(string isbn)
        {
            using var conn = _database.OpenConnection();

            return conn.Query<int>("SELECT \"Id\" FROM \"Works\" WHERE \"Isbn\" = @isbn", new { isbn }).ToList();
        }
    }
}
