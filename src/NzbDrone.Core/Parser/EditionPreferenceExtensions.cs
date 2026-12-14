using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser
{
    public static class EditionPreferenceExtensions
    {
        public static List<Work> PreferEdition(this SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> candidates, EditionImportMode mode = EditionImportMode.MonitoredEdition)
        {
            var monitoredFirst = mode == EditionImportMode.MonitoredEdition;
            var releaseLanguages = ReleaseLanguages(parsedWorkInfo, series);
            var inMonitored = candidates.Where(w => monitoredFirst && seriesWorks.GetCollections(w).Any(col => col.Monitored)).ToList();
            var inSelected = candidates.Where(w => monitoredFirst && series.SelectedCollectionId.HasValue && seriesWorks.GetCollections(w).Any(col => col.Id == series.SelectedCollectionId.Value)).ToList();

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

        public static Work PickEditionWork(this SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> candidates, HashSet<int> named, EditionImportMode mode = EditionImportMode.MonitoredEdition)
        {
            var monitoredFirst = mode == EditionImportMode.MonitoredEdition;
            var releaseLanguages = ReleaseLanguages(parsedWorkInfo, series);
            var fileEdition = FileEdition(seriesWorks, series, parsedWorkInfo, releaseLanguages, candidates, monitoredFirst);
            var selectedFirst = monitoredFirst ? !candidates.Any(w => seriesWorks.GetCollections(w).Any(col => col.Monitored)) : IsUntagged(parsedWorkInfo, releaseLanguages);

            return candidates
                .Select(w => new { Work = w, Collections = seriesWorks.GetCollections(w) })
                .OrderBy(c => named.Contains(c.Work.Id) ? 0 : 1)
                .ThenBy(c => !fileEdition.HasValue || c.Collections.Any(col => col.Id == fileEdition.Value) ? 0 : 1)
                .ThenBy(c => !monitoredFirst || c.Collections.Any(col => col.Monitored) ? 0 : 1)
                .ThenBy(c => selectedFirst && series.SelectedCollectionId.HasValue && c.Collections.Any(col => col.Id == series.SelectedCollectionId.Value) ? 0 : 1)
                .ThenBy(c => c.Work.Isbn != null && parsedWorkInfo.Isbns.Contains(c.Work.Isbn) ? 0 : 1)
                .ThenBy(c => releaseLanguages.Any() && c.Collections.Any(col => releaseLanguages.Contains(col.GetLanguage())) ? 0 : 1)
                .ThenBy(c => c.Collections.Any(col => MatchesMedium(parsedWorkInfo, col)) ? 0 : 1)
                .ThenBy(c => series.SelectedCollectionId.HasValue && c.Collections.Any(col => col.Id == series.SelectedCollectionId.Value) ? 0 : 1)
                .ThenBy(c => parsedWorkInfo.VolumeNumbers.FirstOrDefault() > 0 && c.Work.VolumeNumber == parsedWorkInfo.VolumeNumbers.First() ? 0 : 1)
                .ThenByDescending(c => c.Collections.Select(col => seriesWorks.Members.Count(m => m.CollectionId == col.Id)).DefaultIfEmpty(0).Max())
                .ThenBy(c => c.Work.Id)
                .Select(c => c.Work)
                .FirstOrDefault();
        }

        private static bool MatchesMedium(ParsedWorkInfo parsedWorkInfo, WorkCollection collection)
        {
            if (parsedWorkInfo.Quality?.SourceDetectionSource != QualityDetectionSource.Name)
            {
                return false;
            }

            return parsedWorkInfo.Quality.Quality?.Source switch
            {
                QualitySource.Digital or QualitySource.Master => collection.Medium == WorkCollectionMedium.Digital,
                QualitySource.Retail or QualitySource.Scan => collection.Medium is WorkCollectionMedium.Paperback or WorkCollectionMedium.Hardcover or WorkCollectionMedium.Print,
                _ => false
            };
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

            return EditionInfo(localWork.Works, localWork.LanguageDetected ? localWork.Languages : new List<Language>(), isbns, localWork.Quality, markers, localWork.FallbackLanguage ?? localWork.DownloadClientChapterInfo?.FallbackLanguage);
        }

        public static ParsedWorkInfo ToEditionInfo(this RemoteWork remoteWork)
        {
            var languages = remoteWork.Languages ?? remoteWork.ParsedWorkInfo.Languages;
            var fellBack = remoteWork.ParsedWorkInfo.Languages.All(l => l == Language.Unknown) && remoteWork.Release?.Languages?.Any() != true && languages.Count == 1 && languages[0] == remoteWork.Series?.OriginalLanguage;

            return EditionInfo(remoteWork.Works, fellBack ? new List<Language>() : languages, remoteWork.ParsedWorkInfo.Isbns, remoteWork.ParsedWorkInfo.Quality, remoteWork.ParsedWorkInfo, remoteWork.ParsedWorkInfo.FallbackLanguage);
        }

        private static ParsedWorkInfo EditionInfo(List<Work> works, List<Language> languages, List<string> isbns, QualityModel quality, ParsedWorkInfo markers, Language fallbackLanguage)
        {
            return new ParsedWorkInfo
            {
                VolumeNumbers = works.Where(w => w.Kind == WorkKind.Volume && w.EffectiveNumber % 1 == 0).Select(w => (int)w.EffectiveNumber.Value).Distinct().ToList(),
                Languages = languages,
                FallbackLanguage = fallbackLanguage,
                Isbns = isbns ?? new List<string>(),
                Quality = quality,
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

        public static bool FitsMatchingEdition(this SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Work> works)
        {
            var languages = ReleaseLanguages(parsedWorkInfo, series);

            if (IsUntagged(parsedWorkInfo, languages))
            {
                return true;
            }

            var volumes = VolumesOf(works);
            var isbnEditions = volumes.Where(v => v.Isbn != null && parsedWorkInfo.Isbns.Contains(v.Isbn)).SelectMany(v => seriesWorks.GetCollections(v)).Select(c => c.Id).ToHashSet();

            return volumes.All(v => FitsVolume(seriesWorks, v, isbnEditions, languages));
        }

        private static bool FitsVolume(SeriesWorks seriesWorks, Work volume, HashSet<int> isbnEditions, List<Language> languages)
        {
            var collections = seriesWorks.GetCollections(volume);
            var editionLanguages = collections.Select(c => c.GetLanguage()).Where(l => l != null && l != Language.Unknown).ToList();

            return editionLanguages.Empty() || collections.Any(c => isbnEditions.Contains(c.Id)) || editionLanguages.Any(languages.Contains);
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
                .ThenBy(e => MatchesMedium(e, parsedWorkInfo) ? 0 : 1)
                .ThenBy(e => e.CollectionId)
                .Select(e => e.Collection)
                .FirstOrDefault();
        }

        private static int? FileEdition(SeriesWorks seriesWorks, Series series, ParsedWorkInfo parsedWorkInfo, List<Language> releaseLanguages, List<Work> candidates, bool monitoredFirst)
        {
            if (!parsedWorkInfo.FullVolume || !parsedWorkInfo.IsMultiVolume)
            {
                return null;
            }

            var editions = ContainingEditions(seriesWorks, parsedWorkInfo, candidates, null);
            var selectedFirst = monitoredFirst ? !editions.Any(e => e.Collection?.Monitored == true) : IsUntagged(parsedWorkInfo, releaseLanguages);
            var ordered = editions
                .OrderBy(e => !monitoredFirst || e.Collection?.Monitored == true ? 0 : 1)
                .ThenBy(e => selectedFirst && series.SelectedCollectionId == e.CollectionId ? 0 : 1);

            return ThenByOwnEdition(ordered, parsedWorkInfo, releaseLanguages)
                .ThenBy(e => MatchesMedium(e, parsedWorkInfo) ? 0 : 1)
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

        private static bool MatchesMedium(EditionCandidate edition, ParsedWorkInfo parsedWorkInfo)
        {
            return edition.Collection != null && MatchesMedium(parsedWorkInfo, edition.Collection);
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
