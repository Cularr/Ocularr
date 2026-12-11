using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Works
{
    public interface IWorkLinkRepository : IBasicRepository<WorkLink>
    {
        List<WorkLink> GetByWorkIds(List<int> workIds);
        List<int> GetSharingSeriesIds(int seriesId);
        void InsertMany(IDbConnection connection, IDbTransaction transaction, IEnumerable<WorkLink> links);
    }

    public class WorkLinkRepository : BasicRepository<WorkLink>, IWorkLinkRepository
    {
        public WorkLinkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkLink> GetByWorkIds(List<int> workIds)
        {
            return Query(l => workIds.Contains(l.WorkId));
        }

        public List<int> GetSharingSeriesIds(int seriesId)
        {
            var found = new HashSet<int> { seriesId };
            var pending = new[] { seriesId };
            var filter = _database.DatabaseType == DatabaseType.PostgreSQL ? "= ANY(@pending)" : "IN @pending";

            using (var conn = _database.OpenConnection())
            {
                while (pending.Any())
                {
                    pending = conn.Query<int>($"SELECT DISTINCT \"Other\".\"SeriesId\" FROM \"WorkLinks\" JOIN \"WorkLinks\" AS \"Other\" ON \"Other\".\"WorkId\" = \"WorkLinks\".\"WorkId\" WHERE \"WorkLinks\".\"SeriesId\" {filter}", new { pending })
                                  .Where(found.Add)
                                  .ToArray();
                }
            }

            return found.ToList();
        }

        public void InsertMany(IDbConnection connection, IDbTransaction transaction, IEnumerable<WorkLink> links)
        {
            foreach (var link in links)
            {
                Insert(connection, transaction, link);
            }
        }
    }
}
