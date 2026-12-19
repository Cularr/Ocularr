using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Profiles.Editions;

namespace NzbDrone.Core.Works
{
    public static class DefaultCollectionSelector
    {
        public static List<WorkCollection> Select(Series series, List<WorkCollection> collections, List<WorkCollectionMember> members, EditionProfile profile, Dictionary<int, int> fileCounts = null)
        {
            var candidates = collections;
            var mostFiles = fileCounts?.Values.DefaultIfEmpty(0).Max() ?? 0;

            if (mostFiles > 0)
            {
                candidates = candidates.Where(c => fileCounts.GetValueOrDefault(c.Id) == mostFiles).ToList();
            }

            var sizes = members.GroupBy(m => m.CollectionId).ToDictionary(g => g.Key, g => g.Count());

            return EditionProfileSelector.Select(candidates, sizes, series, profile);
        }

        public static Order OrderingFor(WorkKind kind) => kind switch
        {
            WorkKind.Chapter => Order.Sequential,
            WorkKind.Magazine => Order.Chronological,
            _ => Order.Hierarchical
        };
    }
}
