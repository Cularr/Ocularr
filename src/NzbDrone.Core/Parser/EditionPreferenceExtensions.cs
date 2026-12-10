using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser
{
    public static class EditionPreferenceExtensions
    {
        public static List<Work> PreferEdition(this SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> candidates)
        {
            var releaseLanguages = ReleaseLanguages(parsedWorkInfo, series);
            var inMonitored = candidates.Where(w => seriesWorks.GetCollections(w).Any(col => col.Monitored)).ToList();
            var inSelected = candidates.Where(w => series.SelectedCollectionId.HasValue && seriesWorks.GetCollections(w).Any(col => col.Id == series.SelectedCollectionId.Value)).ToList();

            if (inMonitored.Empty() && inSelected.Any())
            {
                return inSelected;
            }

            candidates = inMonitored.Any() ? inMonitored : candidates;

            var inReleaseLanguage = candidates
                .Where(w => releaseLanguages.Any() && seriesWorks.GetCollections(w).Any(col => releaseLanguages.Contains(col.GetLanguage())))
                .ToList();

            var scoped = inReleaseLanguage.Any() ? inReleaseLanguage : candidates;

            var inSelectedCollection = scoped
                .Where(w => series.SelectedCollectionId.HasValue && seriesWorks.GetCollections(w).Any(col => col.Id == series.SelectedCollectionId.Value))
                .ToList();

            return inSelectedCollection.Any() ? inSelectedCollection : scoped;
        }

        public static Work PickEditionWork(this SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> candidates, HashSet<int> named)
        {
            var releaseLanguages = ReleaseLanguages(parsedWorkInfo, series);
            var fileEdition = FileEdition(seriesWorks, series, parsedWorkInfo, releaseLanguages, candidates);
            var noneMonitored = !candidates.Any(w => seriesWorks.GetCollections(w).Any(col => col.Monitored));

            return candidates
                .Select(w => new { Work = w, Collections = seriesWorks.GetCollections(w) })
                .OrderBy(c => named.Contains(c.Work.Id) ? 0 : 1)
                .ThenBy(c => !fileEdition.HasValue || c.Collections.Any(col => col.Id == fileEdition.Value) ? 0 : 1)
                .ThenBy(c => c.Collections.Any(col => col.Monitored) ? 0 : 1)
                .ThenBy(c => noneMonitored && series.SelectedCollectionId.HasValue && c.Collections.Any(col => col.Id == series.SelectedCollectionId.Value) ? 0 : 1)
                .ThenBy(c => c.Work.Isbn != null && parsedWorkInfo.Isbns.Contains(c.Work.Isbn) ? 0 : 1)
                .ThenBy(c => releaseLanguages.Any() && c.Collections.Any(col => releaseLanguages.Contains(col.GetLanguage())) ? 0 : 1)
                .ThenBy(c => series.SelectedCollectionId.HasValue && c.Collections.Any(col => col.Id == series.SelectedCollectionId.Value) ? 0 : 1)
                .ThenBy(c => parsedWorkInfo.VolumeNumbers.FirstOrDefault() > 0 && c.Work.VolumeNumber == parsedWorkInfo.VolumeNumbers.First() ? 0 : 1)
                .ThenByDescending(c => c.Collections.Select(col => seriesWorks.Members.Count(m => m.CollectionId == col.Id)).DefaultIfEmpty(0).Max())
                .ThenBy(c => c.Work.Id)
                .Select(c => c.Work)
                .FirstOrDefault();
        }

        private static List<Language> ReleaseLanguages(ParsedWorkInfo parsedWorkInfo, Series series)
        {
            var languages = parsedWorkInfo.Languages.Select(l => l == Language.Original ? series?.OriginalLanguage : l).Where(l => l != null && l != Language.Unknown).ToList();
            var fallback = parsedWorkInfo.FallbackLanguage == Language.Original ? series?.OriginalLanguage : parsedWorkInfo.FallbackLanguage;

            return languages.Any() || fallback == null || fallback == Language.Unknown ? languages : new List<Language> { fallback };
        }

        private static bool IsUntagged(ParsedWorkInfo parsedWorkInfo, List<Language> releaseLanguages)
        {
            return releaseLanguages.Empty() && parsedWorkInfo.Isbns.Empty();
        }

        public static ParsedWorkInfo ToEditionInfo(this LocalWork localWork)
        {
            var isbns = localWork.Evidence?.Isbns is { Count: > 0 } evidenceIsbns ? evidenceIsbns : localWork.FileChapterInfo?.Isbns;

            var markers = localWork.FileChapterInfo ?? localWork.FolderChapterInfo ?? localWork.DownloadClientChapterInfo;

            return new ParsedWorkInfo
            {
                VolumeNumbers = localWork.Works.Where(w => w.Kind == WorkKind.Volume && w.EffectiveNumber % 1 == 0).Select(w => (int)w.EffectiveNumber.Value).Distinct().ToList(),
                Languages = localWork.LanguageDetected ? localWork.Languages : new List<Language>(),
                FallbackLanguage = localWork.FallbackLanguage ?? localWork.DownloadClientChapterInfo?.FallbackLanguage,
                Isbns = isbns ?? new List<string>(),
                Quality = localWork.Quality,
                CollectedEdition = markers?.CollectedEdition ?? false,
                ColoredEdition = markers?.ColoredEdition ?? false
            };
        }

        public static WorkCollection GetOwnEdition(this SeriesWorks seriesWorks, Series series, LocalWork localWork)
        {
            return OwnEdition(seriesWorks, series, localWork.ToEditionInfo(), VolumesOf(localWork.Works), false);
        }

        public static WorkCollection GetMatchingEdition(this SeriesWorks seriesWorks, Series series, LocalWork localWork)
        {
            return OwnEdition(seriesWorks, series, localWork.ToEditionInfo(), VolumesOf(localWork.Works), true);
        }

        private static List<Work> VolumesOf(List<Work> works)
        {
            return works.Where(w => w.Kind == WorkKind.Volume).ToList();
        }

        private static WorkCollection OwnEdition(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> volumes, bool matchingOnly)
        {
            var releaseLanguages = ReleaseLanguages(parsedWorkInfo, series);
            var untagged = matchingOnly && IsUntagged(parsedWorkInfo, releaseLanguages);
            var containing = ContainingEditions(seriesWorks, parsedWorkInfo, null, volumes).Where(e => e.Collection != null).ToList();
            var marked = containing.MatchEditionMarkers(e => new List<WorkCollection> { e.Collection }, parsedWorkInfo);
            var editions = containing
                .Where(e => MatchesIsbn(e, parsedWorkInfo) || marked.Contains(e))
                .Where(e => !matchingOnly || untagged || MatchesIsbn(e, parsedWorkInfo) || MatchesLanguage(e, releaseLanguages));

            return ThenByOwnEdition(editions.OrderBy(e => untagged && e.CollectionId == series.SelectedCollectionId ? 0 : 1), parsedWorkInfo, releaseLanguages)
                .ThenByDescending(e => e.Size)
                .ThenBy(e => e.CollectionId)
                .Select(e => e.Collection)
                .FirstOrDefault();
        }

        private static int? FileEdition(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Language> releaseLanguages, List<Work> candidates)
        {
            if (!parsedWorkInfo.FullVolume || !parsedWorkInfo.IsMultiVolume)
            {
                return null;
            }

            var editions = ContainingEditions(seriesWorks, parsedWorkInfo, candidates, null);
            var noneMonitored = !editions.Any(e => e.Collection?.Monitored == true);
            var ordered = editions
                .OrderBy(e => e.Collection?.Monitored == true ? 0 : 1)
                .ThenBy(e => noneMonitored && series.SelectedCollectionId == e.CollectionId ? 0 : 1);

            return ThenByOwnEdition(ordered, parsedWorkInfo, releaseLanguages)
                .ThenBy(e => series.SelectedCollectionId == e.CollectionId ? 0 : 1)
                .ThenByDescending(e => e.Size)
                .ThenBy(e => e.CollectionId)
                .Select(e => (int?)e.CollectionId)
                .FirstOrDefault();
        }

        private static List<EditionCandidate> ContainingEditions(SeriesWorks seriesWorks, ParsedWorkInfo parsedWorkInfo, List<Work> candidates, List<Work> fileVolumes)
        {
            var volumes = seriesWorks.Works.Where(w => w.Kind == WorkKind.Volume).DistinctBy(w => w.Id).ToDictionary(w => w.Id);

            return seriesWorks.Members
                .GroupBy(m => m.CollectionId)
                .Select(g =>
                {
                    var editionVolumes = g.Select(m => volumes.GetValueOrDefault(m.WorkId)).Where(v => v != null).ToList();

                    return new EditionCandidate
                    {
                        CollectionId = g.Key,
                        Volumes = editionVolumes,
                        Matched = fileVolumes?.Any() == true
                            ? fileVolumes.Select(v => seriesWorks.GetCounterpart(v, g.Key)).ToList()
                            : parsedWorkInfo.VolumeNumbers.Select(n => editionVolumes.FirstOrDefault(v => v.MatchesNumber(n))).ToList(),
                        Size = g.Count(),
                        Collection = seriesWorks.Collections.FirstOrDefault(c => c.Id == g.Key)
                    };
                })
                .Where(e => e.Matched.Any() && e.Matched.All(v => v != null) && (candidates == null || e.Volumes.Any(candidates.Contains)))
                .ToList();
        }

        private static IOrderedEnumerable<EditionCandidate> ThenByOwnEdition(IOrderedEnumerable<EditionCandidate> editions, ParsedWorkInfo parsedWorkInfo, List<Language> releaseLanguages)
        {
            return editions
                .ThenBy(e => MatchesIsbn(e, parsedWorkInfo) ? 0 : 1)
                .ThenBy(e => MatchesLanguage(e, releaseLanguages) ? 0 : 1);
        }

        private static bool MatchesIsbn(EditionCandidate edition, ParsedWorkInfo parsedWorkInfo)
        {
            return edition.Matched.Any(v => v.Isbn != null && parsedWorkInfo.Isbns.Contains(v.Isbn));
        }

        private static bool MatchesLanguage(EditionCandidate edition, List<Language> releaseLanguages)
        {
            return edition.Collection?.GetLanguage() is { } language && releaseLanguages.Contains(language);
        }

        private sealed class EditionCandidate
        {
            public int CollectionId { get; set; }
            public List<Work> Volumes { get; set; }
            public List<Work> Matched { get; set; }
            public int Size { get; set; }
            public WorkCollection Collection { get; set; }
        }
    }
}
