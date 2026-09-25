using System.Linq;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SpecialChapterSearchCriteria : SearchCriteriaBase
    {
        public string[] ChapterQueryTitles { get; set; }

        public override string ToString()
        {
            var chapterTitles = ChapterQueryTitles.ToList();

            if (chapterTitles.Count > 0)
            {
                return $"[{Series.Title} ({Series.Ordering})] Specials";
            }

            return $"[{Series.Title} ({Series.Ordering}): {string.Join(",", ChapterQueryTitles)}]";
        }
    }
}
