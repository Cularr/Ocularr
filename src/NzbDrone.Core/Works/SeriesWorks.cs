using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Works
{
    public class SeriesWorks
    {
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
