using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource
{
    public class SeriesInfo
    {
        public SeriesInfo()
        {
            Works = new List<Work>();
            Bindings = new List<ForeignWorkBinding>();
            Collections = new List<ForeignWorkCollection>();
            AlternativeTitles = new List<AlternativeTitle>();
            ExternalLinks = new List<ExternalLink>();
            WorkReplacements = new List<WorkReplacement>();
        }

        public Series Series { get; set; }
        public List<Work> Works { get; set; }
        public List<ForeignWorkBinding> Bindings { get; set; }
        public List<ForeignWorkCollection> Collections { get; set; }
        public List<AlternativeTitle> AlternativeTitles { get; set; }
        public List<ExternalLink> ExternalLinks { get; set; }
        public List<SeriesTranslation> Translations { get; set; }
        public List<WorkReplacement> WorkReplacements { get; set; }
        public bool WorksStale { get; set; }

        public List<ForeignWorkCollection> GetEditionCollections()
        {
            var works = Works.DistinctBy(w => w.ForeignWorkId).ToDictionary(w => w.ForeignWorkId);
            var yearVolumeIds = Bindings.Where(b => works.GetValueOrDefault(b.ParentWorkId).IsYearVolumeOf(works.GetValueOrDefault(b.ChildWorkId)))
                                        .Select(b => b.ParentWorkId)
                                        .ToHashSet();

            return Collections.Where(c => c.WorkIds.Empty() || !c.WorkIds.All(yearVolumeIds.Contains)).ToList();
        }

        public SeriesWorks ToTemporarySeriesWorks()
        {
            var works = Works.DistinctBy(w => w.ForeignWorkId).ToList();

            for (var i = 0; i < works.Count; i++)
            {
                works[i].Id = i + 1;
            }

            var byForeignId = works.ToDictionary(w => w.ForeignWorkId);
            var seriesWorks = new SeriesWorks { Works = works, Bindings = ForeignWorkBinding.Map(Bindings, byForeignId, 0) };

            foreach (var remote in GetEditionCollections())
            {
                remote.Collection.Id = seriesWorks.Collections.Count + 1;
                seriesWorks.Collections.Add(remote.Collection);
                seriesWorks.Members.AddRange(remote.MapMembers(remote.Collection.Id, byForeignId, 0));
            }

            seriesWorks.ApplyLayout(null);

            return seriesWorks;
        }
    }

    public record ForeignWorkBinding(Guid ParentWorkId, Guid ChildWorkId, int? Position = null)
    {
        public static List<WorkBinding> Map(IEnumerable<ForeignWorkBinding> bindings, IReadOnlyDictionary<Guid, Work> works, int seriesId)
        {
            return bindings.Where(b => b.ParentWorkId != b.ChildWorkId && works.ContainsKey(b.ParentWorkId) && works.ContainsKey(b.ChildWorkId))
                           .Select(b => new WorkBinding
                           {
                               SeriesId = seriesId,
                               ParentWorkId = works[b.ParentWorkId].Id,
                               ChildWorkId = works[b.ChildWorkId].Id,
                               Position = b.Position
                           })
                           .DistinctBy(b => new { b.ParentWorkId, b.ChildWorkId })
                           .ToList();
        }
    }

    public record ForeignWorkCollection(WorkCollection Collection, List<Guid> WorkIds)
    {
        public List<WorkCollectionMember> MapMembers(int collectionId, IReadOnlyDictionary<Guid, Work> works, int seriesId)
        {
            var position = 0;

            return WorkIds.Distinct()
                          .Where(works.ContainsKey)
                          .Select(id => new WorkCollectionMember
                          {
                              SeriesId = seriesId,
                              CollectionId = collectionId,
                              WorkId = works[id].Id,
                              Position = ++position
                          })
                          .ToList();
        }
    }
}
