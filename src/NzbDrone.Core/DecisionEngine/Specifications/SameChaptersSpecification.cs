using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameChaptersSpecification
    {
        private readonly IWorkService _workService;

        public SameChaptersSpecification(IWorkService workService)
        {
            _workService = workService;
        }

        public bool IsSatisfiedBy(List<Work> chapters)
        {
            var chapterIds = chapters.SelectList(e => e.Id);
            var workFileIds = chapters.Where(c => c.FileState == WorkFileState.Direct).SelectMany(c => c.WorkFiles.Value).Select(f => f.Id).Distinct();

            foreach (var workFileId in workFileIds)
            {
                var chaptersInFile = _workService.GetWorksByFileId(workFileId);

                if (chaptersInFile.Select(e => e.Id).Except(chapterIds).Any())
                {
                    return false;
                }
            }

            return true;
        }
    }
}
