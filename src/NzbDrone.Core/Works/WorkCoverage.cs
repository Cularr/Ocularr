using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Works
{
    public class CoveredWork
    {
        public Work Work { get; set; }
        public List<WorkFile> Files { get; set; }
    }

    public class WorkCoverage
    {
        public List<CoveredWork> Units { get; set; } = new();
        public List<WorkFile> Files { get; set; } = new();
        public List<WorkFile> BlockingFiles { get; set; } = new();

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
                Units = Units.Select(u => new CoveredWork { Work = u.Work, Files = u.Files.Where(Keep).ToList() }).ToList(),
                Files = Files.Where(Keep).ToList(),
                BlockingFiles = BlockingFiles.Where(Keep).ToList()
            };
        }

        public static WorkCoverage Build(List<Work> works, SeriesWorks seriesWorks, Func<WorkFile, List<Work>> worksInFile)
        {
            var coverage = new WorkCoverage();

            var units = works
                .SelectMany(w => ExpandVolume(w, seriesWorks))
                .DistinctBy(Key)
                .ToList();

            coverage.Units = units
                .Select(u => new CoveredWork { Work = u, Files = FilesFor(u, seriesWorks) })
                .ToList();

            var files = coverage.Units
                .SelectMany(u => u.Files)
                .Concat(works.Where(w => w.FileState is WorkFileState.Direct or WorkFileState.Partial).SelectMany(w => w.WorkFiles.Value))
                .DistinctBy(Key)
                .ToList();

            var coveredIds = units.Concat(works).Select(w => w.Id).ToHashSet();

            foreach (var file in files)
            {
                var fileWorks = (worksInFile(file) ?? new List<Work>())
                    .SelectMany(w => ExpandVolume(w, seriesWorks));

                if (fileWorks.All(w => coveredIds.Contains(w.Id)))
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
            var files = unit.FileState is WorkFileState.Direct or WorkFileState.Partial ? unit.WorkFiles.Value : new List<WorkFile>();

            if (seriesWorks == null || unit.FileState == WorkFileState.Missing)
            {
                return files;
            }

            return files
                .Concat(seriesWorks.GetParents(unit)
                    .Where(p => p.FileState == WorkFileState.Direct)
                    .SelectMany(p => p.WorkFiles.Value))
                .DistinctBy(Key)
                .ToList();
        }

        private static object Key(Work work) => work.Id > 0 ? work.Id : work;

        private static object Key(WorkFile file) => file.Id > 0 ? file.Id : file;
    }
}
