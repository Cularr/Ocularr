using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Works
{
    public static class WorkLinkExtensions
    {
        public static List<int> SeriesLinkedToAll(this IEnumerable<WorkLink> links, ICollection<int> workIds)
        {
            return links.GroupBy(l => l.SeriesId)
                        .Where(g => workIds.All(id => g.Any(l => l.WorkId == id)))
                        .Select(g => g.Key)
                        .ToList();
        }

        public static List<int> SeriesWantingAll(this IEnumerable<WorkLink> links, ICollection<int> workIds)
        {
            return links.GroupBy(l => l.SeriesId)
                        .Where(g => g.All(l => l.Monitored && l.InMonitoredEdition))
                        .SelectMany(g => g)
                        .SeriesLinkedToAll(workIds);
        }

        public static List<int> WorkIds(this WorkFile workFile)
        {
            return (workFile.Works?.Value ?? new List<Work>()).Select(w => w.Id).Distinct().ToList();
        }

        public static bool IsVolumeFile(this WorkFile workFile)
        {
            var works = workFile.Works?.Value;

            return works != null && works.Count > 0 && works.All(w => w.Kind == WorkKind.Volume);
        }
    }
}
