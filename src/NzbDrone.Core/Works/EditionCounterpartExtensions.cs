using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Works
{
    public static class EditionCounterpartExtensions
    {
        public static Work GetCounterpart(this SeriesWorks seriesWorks, Work volume, int collectionId)
        {
            var memberIds = seriesWorks.Members.Where(m => m.CollectionId == collectionId).Select(m => m.WorkId).ToHashSet();
            var targets = seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume && memberIds.Contains(w.Id)).DistinctBy(w => w.Id).ToList();
            var chapters = ChildIds(seriesWorks, volume);

            return targets.FirstOrDefault(t => t.Id == volume.Id) ??
                   targets.FirstOrDefault(t => chapters.Any() && ChildIds(seriesWorks, t).SetEquals(chapters)) ??
                   targets.FirstOrDefault(t => volume.EffectiveNumber.HasValue && t.MatchesNumber(volume.EffectiveNumber.Value));
        }

        public static List<Work> PreferWorks(this SeriesWorks seriesWorks, List<Work> works, HashSet<int> preferredIds)
        {
            return seriesWorks.DropCoveredWorks(works.Select(w => w.Kind != WorkKind.Volume || preferredIds.Contains(w.Id) ? w : seriesWorks.GetCounterparts(w).FirstOrDefault(c => preferredIds.Contains(c.Id) && seriesWorks.HasSameShape(w, c)) ?? w).ToList());
        }

        public static List<Work> DropCoveredWorks(this SeriesWorks seriesWorks, List<Work> works)
        {
            var covered = seriesWorks.GetCoveredIds(works.Where(w => w.Kind == WorkKind.Volume));

            return works.Where(w => w.Kind == WorkKind.Volume || !covered.Contains(w.Id)).ToList();
        }

        public static List<Work> GetCounterparts(this SeriesWorks seriesWorks, Work volume)
        {
            return seriesWorks.Collections
                .Where(c => !seriesWorks.GetCollections(volume).Any(own => own.Id == c.Id))
                .Select(c => seriesWorks.GetCounterpart(volume, c.Id))
                .Where(w => w != null && w.Id != volume.Id)
                .DistinctBy(w => w.Id)
                .ToList();
        }

        public static bool IsValidAssignment(this SeriesWorks seriesWorks, List<int> workIds)
        {
            var volumes = seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume && workIds.Contains(w.Id)).DistinctBy(w => w.Id).ToList();
            var volumeIds = volumes.Select(v => v.Id).ToHashSet();
            var editions = volumes.Select(v => seriesWorks.GetCollections(v).Select(c => c.Id).ToList()).Where(e => e.Any()).ToList();
            var sharedEdition = editions.Empty() || editions.Skip(1).Aggregate(editions[0].AsEnumerable(), (shared, e) => shared.Intersect(e)).Any();

            return sharedEdition && !seriesWorks.GetCoveredIds(volumes).Any(id => !volumeIds.Contains(id) && workIds.Contains(id));
        }

        private static bool HasSameShape(this SeriesWorks seriesWorks, Work volume, Work counterpart)
        {
            var chapters = ChildIds(seriesWorks, volume);
            var counterpartChapters = ChildIds(seriesWorks, counterpart);

            if (chapters.Any() && counterpartChapters.Any())
            {
                var shared = chapters.Count(counterpartChapters.Contains);

                return shared * 2 > chapters.Count && shared * 2 > counterpartChapters.Count;
            }

            return seriesWorks.GetCollections(volume).Any(c => c.IsCollectedEdition()) == seriesWorks.GetCollections(counterpart).Any(c => c.IsCollectedEdition());
        }

        private static HashSet<int> ChildIds(SeriesWorks seriesWorks, Work work)
        {
            return seriesWorks.Bindings.Where(b => b.ParentWorkId == work.Id).Select(b => b.ChildWorkId).ToHashSet();
        }
    }
}
