using System.Collections.Concurrent;
using System.Linq;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SpecialChapterSearchCriteria : SearchCriteriaBase
    {
        public string[] ChapterQueryTitles { get; set; }
        public bool SinglePage { get; set; }
        public ConcurrentDictionary<int, bool> CompleteIndexerIds { get; } = new ConcurrentDictionary<int, bool>();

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
