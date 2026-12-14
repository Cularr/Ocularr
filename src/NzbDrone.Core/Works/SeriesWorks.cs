using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Works
{
    public class SeriesWorks
    {
        public const int DefaultPagesPerChapter = 30;

        private static readonly Regex DoubleIssueRegex = new(@"^(?<first>\d{1,2})/(?<last>\d{1,2})$", RegexOptions.Compiled);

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

        public List<WorkCollection> GetEditions(IEnumerable<Work> works, int? selectedCollectionId)
        {
            return works.SelectMany(GetCollections)
                        .DistinctBy(c => c.Id)
                        .OrderBy(c => c.Id == selectedCollectionId ? 0 : 1)
                        .ThenBy(c => c.Id)
                        .ToList();
        }

        public HashSet<int> GetCoveredIds(IEnumerable<Work> works)
        {
            var known = Works.Select(w => w.Id).ToHashSet();
            var children = Bindings.Where(b => known.Contains(b.ChildWorkId)).ToLookup(b => b.ParentWorkId, b => b.ChildWorkId);
            var covered = new HashSet<int>();
            var pending = new Stack<int>(works.Select(w => w.Id));

            while (pending.Count > 0)
            {
                var id = pending.Pop();

                if (covered.Add(id))
                {
                    foreach (var child in children[id])
                    {
                        pending.Push(child);
                    }
                }
            }

            return covered;
        }

        public HashSet<int> GetToggledIds(IEnumerable<Work> parents)
        {
            var hiddenIds = Works.Where(w => !w.InEdition).Select(w => w.Id).ToHashSet();
            var hiddenParentIds = parents.Where(p => hiddenIds.Contains(p.Id)).Select(p => p.Id).ToHashSet();
            var selectedParents = parents.Where(p => !hiddenParentIds.Contains(p.Id)).ToList();
            var ids = selectedParents.Any() ? GetCoveredIds(selectedParents) : new HashSet<int>();

            ids.UnionWith(hiddenParentIds);

            return ids;
        }

        public HashSet<int> GetMemberIds(int? collectionId)
        {
            return Members.Where(m => m.CollectionId == collectionId).Select(m => m.WorkId).ToHashSet();
        }

        public HashSet<int> GetEditionIds(int? selectedCollectionId)
        {
            var memberIds = GetMemberIds(selectedCollectionId);
            var members = Works.Where(w => memberIds.Contains(w.Id)).ToList();

            return members.Any() ? GetCoveredIds(members) : Works.Select(w => w.Id).ToHashSet();
        }

        public HashSet<int> GetMonitoredEditionIds()
        {
            var monitored = Collections.Where(c => c.Monitored).Select(c => c.Id).ToHashSet();
            var memberIds = Members.Where(m => monitored.Contains(m.CollectionId)).Select(m => m.WorkId).ToHashSet();

            return GetCoveredIds(Works.Where(w => memberIds.Contains(w.Id)));
        }

        public bool Covers(HashSet<int> coveredIds, Work work)
        {
            var known = Works.Select(w => w.Id).ToHashSet();
            var children = Bindings.Where(b => known.Contains(b.ChildWorkId)).ToLookup(b => b.ParentWorkId, b => b.ChildWorkId);
            var results = new Dictionary<int, bool>();
            var visiting = new HashSet<int>();

            bool IsCovered(int id)
            {
                if (coveredIds.Contains(id))
                {
                    return true;
                }

                if (results.TryGetValue(id, out var covered))
                {
                    return covered;
                }

                if (!visiting.Add(id))
                {
                    return false;
                }

                var childIds = children[id].ToList();
                covered = childIds.Count > 0 && childIds.All(IsCovered);
                visiting.Remove(id);
                results[id] = covered;

                return covered;
            }

            return IsCovered(work.Id);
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
            var list = works.ToList();
            var related = GetCoveredIds(list);
            related.UnionWith(list.SelectMany(GetAncestors).Select(w => w.Id));

            return related;
        }

        public List<Work> GetAncestors(Work work)
        {
            var ancestors = new List<Work>();
            var seen = new HashSet<int> { work.Id };
            var pending = new Stack<Work>(new[] { work });

            while (pending.Count > 0)
            {
                foreach (var parent in GetParents(pending.Pop()))
                {
                    if (seen.Add(parent.Id))
                    {
                        ancestors.Add(parent);
                        pending.Push(parent);
                    }
                }
            }

            return ancestors;
        }

        public int GetExpectedPageCount(IEnumerable<Work> works, int pagesPerChapter)
        {
            var perChapter = pagesPerChapter > 0 ? pagesPerChapter : DefaultPagesPerChapter;

            int PagesOf(Work work)
            {
                if (work.PageCount > 0)
                {
                    return work.PageCount.Value;
                }

                var parts = GetChildren(work).Where(w => w.Kind == WorkKind.PartialChapter).ToList();

                return parts.Any() && parts.All(p => p.PageCount > 0) ? parts.Sum(p => p.PageCount.Value) : perChapter;
            }

            return works.Sum(w => w.PageCount > 0 || w.Kind != WorkKind.Volume || GetChildren(w).Empty() ? PagesOf(w) : GetChildren(w).Sum(PagesOf));
        }

        public List<Work> GetChildren(Work work)
        {
            var positions = Bindings.Where(b => b.ParentWorkId == work.Id).GroupBy(b => b.ChildWorkId).ToDictionary(g => g.Key, g => g.Min(b => b.Position));

            return OrderByPosition(Works.Where(w => positions.ContainsKey(w.Id)), w => positions[w.Id]);
        }

        public List<Work> GetPartialChapters(Work chapter)
        {
            if (chapter.Kind != WorkKind.Chapter)
            {
                return new List<Work>();
            }

            var descendantIds = GetCoveredIds(new[] { chapter });

            return Works.Where(w => w.Kind == WorkKind.PartialChapter && descendantIds.Contains(w.Id)).ToList();
        }

        public List<Work> GetVolumes(Work work)
        {
            if (work.Kind == WorkKind.Volume)
            {
                return [work];
            }

            var parents = work.Kind == WorkKind.PartialChapter ? GetAncestors(work) : GetParents(work);

            return parents.Where(p => p.Kind == WorkKind.Volume).ToList();
        }

        public Work GetEditionVolume(Work work)
        {
            return GetVolumes(work).FirstOrDefault(v => v.InEdition);
        }

        public List<Work> GetEditionChapters(Work volume)
        {
            return GetChildren(volume).Where(w => w.Kind == WorkKind.Chapter && w.InEdition).ToList();
        }

        public List<int> GetVolumeIds(IEnumerable<Work> works)
        {
            return works.SelectMany(GetVolumes).Select(v => v.Id).Distinct().Except(GetYearVolumeIds()).ToList();
        }

        public List<Work> ApplyLayout(int? selectedCollectionId)
        {
            var positions = selectedCollectionId.HasValue
                ? Members.Where(m => m.CollectionId == selectedCollectionId.Value).ToDictionary(m => m.WorkId, m => m.Position)
                : new Dictionary<int, int>();
            var yearVolumes = GetYearVolumes();
            var yearVolumeIds = GetYearVolumeIds();
            var editionIds = GetEditionIds(selectedCollectionId);
            var monitoredIds = GetMonitoredEditionIds();

            var ordered = Works
                .GroupBy(w => w.Kind)
                .SelectMany(g => OrderByPosition(g, w => null).Select((w, i) => new WorkPosition(w, positions.TryGetValue(w.Id, out var position) ? position : i + 1)))
                .ToList();
            var chapterNumbers = ordered.Where(o => o.Work.Kind == WorkKind.Chapter).DistinctBy(o => o.Work.Id).ToDictionary(o => o.Work.Id, o => o.Position);

            return ordered.Where(o =>
            {
                var volumeNumber = (int?)GetVolumeNumber(o.Work, selectedCollectionId, yearVolumes, yearVolumeIds);
                var absoluteNumber = o.Work.Kind == WorkKind.PartialChapter ? GetAncestors(o.Work).Where(a => a.Kind == WorkKind.Chapter).Select(a => (int?)chapterNumbers[a.Id]).FirstOrDefault() : o.Position;
                var inEdition = editionIds.Contains(o.Work.Id);
                var inMonitoredEdition = monitoredIds.Contains(o.Work.Id);

                if (o.Work.VolumeNumber == volumeNumber && o.Work.AbsoluteNumber == absoluteNumber && o.Work.InEdition == inEdition && o.Work.InMonitoredEdition == inMonitoredEdition)
                {
                    return false;
                }

                o.Work.VolumeNumber = volumeNumber;
                o.Work.AbsoluteNumber = absoluteNumber;
                o.Work.InEdition = inEdition;
                o.Work.InMonitoredEdition = inMonitoredEdition;
                return true;
            }).Select(o => o.Work).ToList();
        }

        public decimal? GetVolumeNumber(Work work, int? selectedCollectionId)
        {
            return GetVolumeNumber(work, selectedCollectionId, GetYearVolumes(), GetYearVolumeIds());
        }

        public List<Work> GetParents(Work work)
        {
            var parentIds = Bindings.Where(b => b.ChildWorkId == work.Id).Select(b => b.ParentWorkId).ToHashSet();

            return Works.Where(w => parentIds.Contains(w.Id)).ToList();
        }

        public HashSet<int> GetYearVolumeIds() => GetYearVolumeParents().SelectMany(g => g).Select(v => v.Id).ToHashSet();

        public List<Work> GetLabelWorks(IEnumerable<Work> works, string label)
        {
            var yearVolumes = GetYearVolumes();

            return works.Where(w => w.MatchesLabel(label) || Work.LabelMatches(GetIssueLabel(w, yearVolumes), label)).ToList();
        }

        public List<IssueOfYear> GetIssuesOfYear()
        {
            var yearVolumes = GetYearVolumes();

            return Works.Select(w => Work.ParseIssueOfYear(GetIssueLabel(w, yearVolumes))).Where(i => i.HasValue).Select(i => i.Value).ToList();
        }

        public List<Work> FilterIssueYears(IEnumerable<Work> works, int? year, string releaseDate, Func<List<Work>, HashSet<int>> getNamedIds)
        {
            var yearVolumes = GetYearVolumes();

            return works.GroupBy(w => w.EffectiveNumber).SelectMany(g =>
            {
                var issues = g.Where(w => yearVolumes.ContainsKey(w.Id)).ToList();

                if (issues.Any() && getNamedIds(g.ToList()).Any())
                {
                    return g;
                }

                var fitting = year.HasValue
                    ? issues.Where(w => yearVolumes[w.Id].EffectiveNumber == year).ToList()
                    : issues.Select(w => yearVolumes[w.Id].EffectiveNumber).Distinct().Count() < 2
                        ? issues
                        : issues.Where(w => releaseDate.IsNotNullOrWhiteSpace() && w.ReleaseDate?.StartsWith(releaseDate, StringComparison.Ordinal) == true).ToList();

                return fitting.Any() ? fitting : issues.Any() ? Enumerable.Empty<Work>() : g;
            }).ToList();
        }

        private decimal? GetVolumeNumber(Work work, int? selectedCollectionId, Dictionary<int, Work> yearVolumes, HashSet<int> yearVolumeIds)
        {
            if (work.Kind == WorkKind.Volume)
            {
                return work.EffectiveNumber;
            }

            if (work.Kind == WorkKind.Magazine)
            {
                return yearVolumes.GetValueOrDefault(work.Id)?.EffectiveNumber ?? work.ReleaseDateUtc?.Year ?? 0;
            }

            var volumes = GetVolumes(work).Where(v => !yearVolumeIds.Contains(v.Id)).ToList();

            if (selectedCollectionId.HasValue)
            {
                var selectedMembers = GetMemberIds(selectedCollectionId);
                var selected = volumes.Where(v => selectedMembers.Contains(v.Id)).ToList();

                if (selected.Any())
                {
                    volumes = selected;
                }
            }

            return volumes.Min(v => v.EffectiveNumber);
        }

        private ILookup<int, Work> GetYearVolumeParents()
        {
            var works = Works.DistinctBy(w => w.Id).ToDictionary(w => w.Id);

            return Bindings.Where(b => works.GetValueOrDefault(b.ParentWorkId).IsYearVolumeOf(works.GetValueOrDefault(b.ChildWorkId)))
                           .ToLookup(b => b.ChildWorkId, b => works[b.ParentWorkId]);
        }

        private Dictionary<int, Work> GetYearVolumes()
        {
            return GetYearVolumeParents().ToDictionary(g => g.Key, g => g.MinBy(v => v.EffectiveNumber));
        }

        private string GetIssueLabel(Work work, Dictionary<int, Work> yearVolumes)
        {
            if (!yearVolumes.TryGetValue(work.Id, out var yearVolume) || yearVolume.EffectiveNumber is not { } year || Work.ParseIssueOfYear(work.NumberLabel).HasValue)
            {
                return work.NumberLabel;
            }

            var number = work.NumberLabel.IsNotNullOrWhiteSpace() ? DoubleIssueRegex.Replace(work.NumberLabel.Trim(), "${first}-${last}") : work.Number?.ToString("0.##", CultureInfo.InvariantCulture);

            return number == null ? null : $"{number}/{year.ToString("0", CultureInfo.InvariantCulture)}";
        }

        private List<Work> OrderByPosition(IEnumerable<Work> works, Func<Work, int?> position)
        {
            return works.OrderBy(w => position(w) is null).ThenBy(position).ThenBy(w => w.Number is null).ThenBy(w => w.Number).ThenBy(w => w.NumberLabel).ThenBy(w => w.Id).ToList();
        }

        private sealed record WorkPosition(Work Work, int Position);
    }
}
