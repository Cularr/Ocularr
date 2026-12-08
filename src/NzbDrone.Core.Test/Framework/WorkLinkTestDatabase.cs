using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Framework
{
    public static class WorkLinkTestDatabase
    {
        public static void InsertLinks(IDatabase database, IEnumerable<Work> works)
        {
            using var conn = database.OpenConnection();

            conn.Execute("INSERT INTO \"WorkLinks\" (\"SeriesId\", \"WorkId\", \"Monitored\", \"VolumeNumber\", \"AbsoluteNumber\", \"InEdition\", \"InMonitoredEdition\", \"LastSearchTime\", \"Added\") VALUES (@SeriesId, @Id, @Monitored, @VolumeNumber, @AbsoluteNumber, @InEdition, @InMonitoredEdition, @LastSearchTime, @Added)", works);
        }

        public static void ApplyLinks(IDatabase database, List<Work> works)
        {
            if (!works.Any())
            {
                return;
            }

            using var conn = database.OpenConnection();

            var links = conn.Query<WorkLink>("SELECT * FROM \"WorkLinks\" ORDER BY \"Id\"").GroupBy(l => l.WorkId).ToDictionary(g => g.Key, g => g.First());

            foreach (var work in works.Where(w => links.ContainsKey(w.Id)))
            {
                WorkLink.Apply(work, links[work.Id]);
            }
        }
    }
}
