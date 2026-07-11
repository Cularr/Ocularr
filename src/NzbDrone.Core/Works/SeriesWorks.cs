using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Works
{
    public class SeriesWorks
    {
        public const int DefaultPagesPerChapter = 30;

        public SeriesWorks()
        {
            Works = new List<Work>();
            Collections = new List<WorkCollection>();
            Members = new List<WorkCollectionMember>();
            Bindings = new List<WorkBinding>();
        }

        public List<Work> Works { get; set; }
        public List<WorkCollection> Collections { get; set; }
        public List<WorkCollectionMember> Members { get; set; }
        public List<WorkBinding> Bindings { get; set; }

        public List<WorkCollection> GetCollections(Work work)
        {
            var collectionIds = Members.Where(m => m.WorkId == work.Id).Select(m => m.CollectionId).ToHashSet();

            return Collections.Where(c => collectionIds.Contains(c.Id)).ToList();
        }

        public HashSet<int> GetCoveredIds(IEnumerable<Work> works)
        {
            return works.SelectMany(w => GetChildren(w).Append(w)).Select(w => w.Id).ToHashSet();
        }

        public HashSet<int> GetEditionIds(int? selectedCollectionId)
        {
            var memberIds = Members.Where(m => m.CollectionId == selectedCollectionId).Select(m => m.WorkId).ToHashSet();
            var members = Works.Where(w => memberIds.Contains(w.Id)).ToList();

            return members.Any() ? GetCoveredIds(members) : Works.Select(w => w.Id).ToHashSet();
        }

        public bool Covers(HashSet<int> coveredIds, Work work)
        {
            return coveredIds.Contains(work.Id) || (GetChildren(work).Any() && GetChildren(work).All(c => coveredIds.Contains(c.Id)));
        }

        public bool CoversAll(IEnumerable<Work> covering, IEnumerable<Work> expected)
        {
            var coveredIds = GetCoveredIds(covering);

            return expected.All(w => Covers(coveredIds, w));
        }

        public bool Overlaps(IEnumerable<Work> first, IEnumerable<Work> second)
        {
            return GetCoveredIds(first).Overlaps(GetCoveredIds(second));
        }

        public HashSet<int> GetRelatedIds(IEnumerable<Work> works)
        {
            return works.SelectMany(w => GetChildren(w).Concat(GetParents(w)).Append(w)).Select(w => w.Id).ToHashSet();
        }

        public int GetExpectedPageCount(IEnumerable<Work> works, int pagesPerChapter)
        {
            var perChapter = pagesPerChapter > 0 ? pagesPerChapter : DefaultPagesPerChapter;

            int PagesOf(Work work) => work.PageCount > 0 ? work.PageCount.Value : perChapter;

            return works.Sum(w => w.PageCount > 0 || !GetChildren(w).Any() ? PagesOf(w) : GetChildren(w).Sum(PagesOf));
        }

        public List<Work> GetChildren(Work work)
        {
            var childIds = Bindings.Where(b => b.ParentWorkId == work.Id).Select(b => b.ChildWorkId).ToHashSet();

            return Works.Where(w => childIds.Contains(w.Id)).ToList();
        }

        public decimal? GetVolumeNumber(Work work, int? selectedCollectionId)
        {
            if (work.Kind == WorkKind.Volume)
            {
                return work.Number;
            }

            var volumes = GetParents(work).Where(p => p.Kind == WorkKind.Volume && p.Number.HasValue).ToList();

            if (selectedCollectionId.HasValue)
            {
                var selectedMembers = Members.Where(m => m.CollectionId == selectedCollectionId.Value).Select(m => m.WorkId).ToHashSet();
                var selected = volumes.Where(v => selectedMembers.Contains(v.Id)).ToList();

                if (selected.Any())
                {
                    volumes = selected;
                }
            }

            return volumes.Min(v => v.Number);
        }

        public List<Work> GetParents(Work work)
        {
            var parentIds = Bindings.Where(b => b.ChildWorkId == work.Id).Select(b => b.ParentWorkId).ToHashSet();

            return Works.Where(w => parentIds.Contains(w.Id)).ToList();
        }
    }
}
