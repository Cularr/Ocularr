using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Works
{
    public static class DefaultCollectionSelector
    {
        public static WorkCollection Select(Order ordering, List<WorkCollection> collections, List<WorkCollectionMember> members, List<Language> preferred, Dictionary<int, int> fileCounts = null)
        {
            var candidates = collections;
            var mostFiles = fileCounts?.Values.DefaultIfEmpty(0).Max() ?? 0;

            if (mostFiles > 0)
            {
                candidates = candidates.Where(c => fileCounts.GetValueOrDefault(c.Id) == mostFiles).ToList();
            }

            var kind = KindFor(ordering);
            var matching = candidates.Where(c => c.Kind == kind).ToList();

            if (matching.Any())
            {
                candidates = matching;
            }

            var sizes = members.GroupBy(m => m.CollectionId).ToDictionary(g => g.Key, g => g.Count());
            var bySize = candidates.OrderByDescending(c => sizes.GetValueOrDefault(c.Id)).ThenBy(c => c.Id).ToList();

            Language CollectionLanguage(WorkCollection collection) =>
                collection.Language.IsNullOrWhiteSpace() ? null : IsoLanguages.Find(collection.Language)?.Language;

            return preferred.Append(Language.English)
                       .Select(language => bySize.FirstOrDefault(c => CollectionLanguage(c) == language))
                       .FirstOrDefault(c => c != null)
                   ?? bySize.FirstOrDefault();
        }

        private static WorkKind KindFor(Order ordering) => ordering switch
        {
            Order.Sequential => WorkKind.Chapter,
            Order.Chronological => WorkKind.Magazine,
            _ => WorkKind.Volume
        };

        public static Order OrderingFor(WorkKind kind) => kind switch
        {
            WorkKind.Chapter => Order.Sequential,
            WorkKind.Magazine => Order.Chronological,
            _ => Order.Hierarchical
        };
    }
}
