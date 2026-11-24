using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public static class LocalSeriesGroupExtensions
    {
        public static IReadOnlyDictionary<string, LocalWorkEvidence> ToEvidence(this IEnumerable<LocalSeriesGroup> groups, IReadOnlyDictionary<string, LocalWorkEvidence> known = null)
        {
            var evidence = known?.ToDictionary(e => e.Key, e => e.Value) ?? new Dictionary<string, LocalWorkEvidence>();

            foreach (var file in groups.SelectMany(g => g.Files))
            {
                evidence.TryAdd(file.Path, file);
            }

            return evidence;
        }
    }
}
