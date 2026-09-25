using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameChaptersSpecification
    {
        private readonly IChapterService _chapterService;

        public SameChaptersSpecification(IChapterService chapterService)
        {
            _chapterService = chapterService;
        }

        public bool IsSatisfiedBy(List<Chapter> chapters)
        {
            var chapterIds = chapters.SelectList(e => e.Id);
            var chapterFileIds = chapters.Where(c => c.ChapterFileId != 0).Select(c => c.ChapterFileId).Distinct();

            foreach (var chapterFileId in chapterFileIds)
            {
                var chaptersInFile = _chapterService.GetChaptersByFileId(chapterFileId);

                if (chaptersInFile.Select(e => e.Id).Except(chapterIds).Any())
                {
                    return false;
                }
            }

            return true;
        }
    }
}
