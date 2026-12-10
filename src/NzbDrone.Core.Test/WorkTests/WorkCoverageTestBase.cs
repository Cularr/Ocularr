using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    public abstract class WorkCoverageTestBase : CoreTest
    {
        protected Dictionary<int, List<Work>> FileWorks { get; } = new();

        protected static Work GivenWork(int id, WorkKind kind)
        {
            return new Work { Id = id, Kind = kind, WorkFiles = new List<WorkFile>() };
        }

        protected WorkFile GivenFile(int id, params Work[] works)
        {
            var file = new WorkFile { Id = id };

            foreach (var work in works)
            {
                work.FileState = WorkFileState.Direct;
                work.WorkFiles = new List<WorkFile> { file };
            }

            FileWorks[id] = works.ToList();

            return file;
        }

        protected WorkCoverage Build(SeriesWorks seriesWorks, params Work[] works)
        {
            return WorkCoverage.Build(works.ToList(), seriesWorks, f => FileWorks.GetValueOrDefault(f.Id));
        }
    }
}
