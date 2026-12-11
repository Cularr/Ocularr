using System.Collections.Generic;
using System.Linq;
using Dapper;
using Moq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Framework
{
    public static class WorkLinkTestDatabase
    {
        public static void InsertLinks(IDatabase database, IEnumerable<Work> works)
        {
            var mainDatabase = new MainDatabase(database);
            var eventAggregator = new Mock<IEventAggregator>().Object;

            new WorkRepository(mainDatabase, eventAggregator, new WorkLinkRepository(mainDatabase, eventAggregator)).InsertLinks(works);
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
