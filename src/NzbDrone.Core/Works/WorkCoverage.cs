using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Works
{
    public class CoveredWork
    {
        public Work Work { get; set; }
        public List<WorkFile> Files { get; set; }
        public List<WorkFile> PartFiles { get; set; } = new();
        public List<Work> Parts { get; set; } = new();
        public bool HasOverlappingPartFiles { get; set; }

        public bool MissesPart => Parts.Any(p => p.FileState == WorkFileState.Missing || !SplitChapterValidator.IsCompleteSet(p.WorkFiles.Value.Where(f => Files.Any(k => k.Id == f.Id)).ToList()));
    }

    public class WorkCoverage
    {
        public List<CoveredWork> Units { get; set; } = new();
        public List<WorkFile> Files { get; set; } = new();
        public List<WorkFile> BlockingFiles { get; set; } = new();
        public List<WorkFile> SubjectFiles { get; set; } = new();

        public List<WorkFile> AllFiles => Files.Concat(BlockingFiles).ToList();

        public WorkCoverage ExceptOtherSplitParts(int? splitPart)
        {
            if (!splitPart.HasValue)
            {
                return this;
            }

            bool Keep(WorkFile file) => !file.IsSplitPart || file.SplitPart == splitPart;

            return new WorkCoverage
            {
                Units = Units.Select(u => new CoveredWork
                {
                    Work = u.Work,
                    Files = u.Files.Where(Keep).ToList(),
                    PartFiles = u.PartFiles.Where(Keep).ToList(),
                    Parts = u.Parts,
                    HasOverlappingPartFiles = u.HasOverlappingPartFiles
                }).ToList(),
                Files = Files.Where(Keep).ToList(),
                BlockingFiles = BlockingFiles.Where(Keep).ToList()
            };
        }

        public WorkCoverage ForSeries(int seriesId)
        {
            List<WorkFile> Own(List<WorkFile> files) => files.Any(f => f.SeriesId == seriesId) ? files.Where(f => f.SeriesId == seriesId).ToList() : files;

            var units = Units.Select(u =>
            {
                var files = Own(u.Files);
                var keys = files.Select(Key).ToHashSet();

                return new CoveredWork
                {
                    Work = u.Work,
                    Files = files,
                    PartFiles = u.PartFiles.Where(f => keys.Contains(Key(f))).ToList(),
                    Parts = u.Parts,
                    HasOverlappingPartFiles = u.HasOverlappingPartFiles
                };
            }).ToList();

            var unitFiles = Units.SelectMany(u => u.Files.Concat(u.PartFiles)).Select(Key).ToHashSet();
            var kept = units.SelectMany(u => u.Files.Concat(u.PartFiles)).Select(Key).ToHashSet();
            var hasOwn = AllFiles.Any(f => f.SeriesId == seriesId);

            bool Keep(WorkFile file) => unitFiles.Contains(Key(file)) ? kept.Contains(Key(file)) : !hasOwn || file.SeriesId == seriesId;

            return new WorkCoverage
            {
                Units = units,
                Files = Files.Where(Keep).ToList(),
                BlockingFiles = BlockingFiles.Where(Keep).ToList()
            };
        }

        public static WorkCoverage Build(List<Work> works, SeriesWorks seriesWorks, Func<WorkFile, List<Work>> worksInFile, bool countUnmonitoredEditions = false)
        {
            var coverage = new WorkCoverage();
            var volumes = works.Where(w => w.Kind == WorkKind.Volume).ToList();
            var members = seriesWorks?.Members ?? new List<WorkCollectionMember>();
            var sources = volumes.SelectMany(v => ExpandVolume(v, seriesWorks).Select(u => new { Unit = Key(u), Volume = v })).ToLookup(s => s.Unit, s => s.Volume);
            var ownIdsByVolume = new Dictionary<int, HashSet<int>>();
            var worksByFile = new Dictionary<object, List<Work>>();

            List<Work> WorksIn(WorkFile file)
            {
                if (!worksByFile.TryGetValue(Key(file), out var fileWorks))
                {
                    fileWorks = worksInFile(file) ?? new List<Work>();
                    worksByFile[Key(file)] = fileWorks;
                }

                return fileWorks;
            }

            HashSet<int> OwnIds(Work volume)
            {
                if (!ownIdsByVolume.TryGetValue(volume.Id, out var ids))
                {
                    var editions = members.Where(m => m.WorkId == volume.Id).Select(m => m.CollectionId).ToHashSet();
                    ids = seriesWorks.GetAncestors(volume).Append(volume).Select(w => w.Id).Concat(members.Where(m => editions.Contains(m.CollectionId)).Select(m => m.WorkId)).ToHashSet();
                    ownIdsByVolume[volume.Id] = ids;
                }

                return ids;
            }

            bool InUnmonitoredEdition(Work volume)
            {
                var editions = seriesWorks.GetCollections(volume);

                return editions.Any() && !editions.Any(c => c.Monitored);
            }

            IEnumerable<Work> ContextsOf(Work owner) => volumes.Contains(owner) ? new[] { owner } : sources[Key(owner)].Any() ? sources[Key(owner)] : volumes;

            bool Keeps(WorkFile file, Work owner, bool withUnmonitored = false)
            {
                if (seriesWorks == null || volumes.Empty())
                {
                    return true;
                }

                var linkedVolumes = WorksIn(file).Where(w => w.Kind == WorkKind.Volume).ToList();

                return ContextsOf(owner).Any(v => linkedVolumes.All(w => OwnIds(v).Contains(w.Id) || (withUnmonitored && InUnmonitoredEdition(w))));
            }

            Func<WorkFile, bool> UnitKeeps(Work unit)
            {
                var withUnmonitored = countUnmonitoredEditions && !FilesFor(unit, seriesWorks).Any(f => Keeps(f, unit));

                return f => Keeps(f, unit, withUnmonitored);
            }

            var units = works
                .SelectMany(w => ExpandVolume(w, seriesWorks))
                .DistinctBy(Key)
                .ToList();

            coverage.Units = units
                .Select(u =>
                {
                    var keeps = UnitKeeps(u);

                    return new CoveredWork
                    {
                        Work = u,
                        Files = FilesFor(u, seriesWorks).Where(keeps).ToList(),
                        PartFiles = PartFilesFor(u, seriesWorks).Where(keeps).ToList(),
                        Parts = PartialChaptersOf(u, seriesWorks),
                        HasOverlappingPartFiles = PartsOf(u, seriesWorks).Any(w => w.WorkFiles.Value.Count(keeps) > 1)
                    };
                })
                .ToList();

            coverage.SubjectFiles = works
                .Where(w => w.FileState is WorkFileState.Direct or WorkFileState.Partial)
                .SelectMany(w => w.WorkFiles.Value.Where(f => Keeps(f, w)))
                .DistinctBy(Key)
                .ToList();

            var files = coverage.Units
                .SelectMany(u => u.Files)
                .Concat(coverage.SubjectFiles)
                .DistinctBy(Key)
                .ToList();

            var coveredIds = seriesWorks?.GetCoveredIds(units.Concat(works)) ?? units.Concat(works).Select(w => w.Id).ToHashSet();

            foreach (var file in files)
            {
                var fileWorks = WorksIn(file).SelectMany(w => ExpandVolume(w, seriesWorks));

                if (fileWorks.All(w => seriesWorks == null ? coveredIds.Contains(w.Id) : seriesWorks.Covers(coveredIds, w)))
                {
                    coverage.Files.Add(file);
                }
                else
                {
                    coverage.BlockingFiles.Add(file);
                }
            }

            return coverage;
        }

        private static IEnumerable<Work> ExpandVolume(Work work, SeriesWorks seriesWorks)
        {
            if (work.Kind != WorkKind.Volume || seriesWorks == null)
            {
                return new[] { work };
            }

            var children = seriesWorks.GetChildren(work);

            return children.Any() ? children : new List<Work> { work };
        }

        private static List<WorkFile> FilesFor(Work unit, SeriesWorks seriesWorks)
        {
            var files = unit.FileState != WorkFileState.Missing ? unit.WorkFiles.Value : new List<WorkFile>();

            if (seriesWorks == null)
            {
                return files;
            }

            var chapterFiles = unit.Kind == WorkKind.PartialChapter
                ? seriesWorks.GetParents(unit).Where(p => p.Kind == WorkKind.Chapter && p.FileState != WorkFileState.Missing).SelectMany(p => p.WorkFiles.Value)
                : Enumerable.Empty<WorkFile>();

            if (unit.FileState == WorkFileState.Missing)
            {
                return files.Concat(chapterFiles).DistinctBy(Key).ToList();
            }

            return files
                .Concat(PartFilesFor(unit, seriesWorks))
                .Concat(seriesWorks.GetAncestors(unit)
                    .Where(p => p.FileState == WorkFileState.Direct)
                    .SelectMany(p => p.WorkFiles.Value))
                .Concat(chapterFiles)
                .DistinctBy(Key)
                .ToList();
        }

        private static List<WorkFile> PartFilesFor(Work unit, SeriesWorks seriesWorks)
        {
            return PartsOf(unit, seriesWorks)
                .SelectMany(w => w.WorkFiles.Value)
                .DistinctBy(Key)
                .ToList();
        }

        private static List<Work> PartialChaptersOf(Work unit, SeriesWorks seriesWorks)
        {
            if (seriesWorks == null || unit.Kind != WorkKind.Chapter)
            {
                return new List<Work>();
            }

            var descendantIds = seriesWorks.GetCoveredIds(new[] { unit });

            return seriesWorks.Works.Where(w => w.Kind == WorkKind.PartialChapter && descendantIds.Contains(w.Id)).ToList();
        }

        private static IEnumerable<Work> PartsOf(Work unit, SeriesWorks seriesWorks)
        {
            if (seriesWorks == null || unit.FileState == WorkFileState.Missing)
            {
                return Enumerable.Empty<Work>();
            }

            var descendantIds = seriesWorks.GetCoveredIds(new[] { unit });

            return seriesWorks.Works
                .Where(w => w.Id != unit.Id && descendantIds.Contains(w.Id) && (w.FileState is WorkFileState.Direct or WorkFileState.Partial || (w.FileState == WorkFileState.Indirect && w.WorkFiles.Value.Any())));
        }

        private static object Key(Work work) => work.Id > 0 ? work.Id : work;

        private static object Key(WorkFile file) => file.Id > 0 ? file.Id : file;
    }
}
