using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.Scene;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SceneChapterMapping
    {
        public Chapter Chapter { get; set; }
        public SearchMode SearchMode { get; set; }
        public List<string> SceneTitles { get; set; }
        public List<string> VolumeSceneTitles { get; set; }
        public int VolumeNumber { get; set; }
        public int ChapterNumber { get; set; }
        public int? AbsoluteChapterNumber { get; set; }

        public override int GetHashCode()
        {
            return SearchMode.GetHashCode() ^ VolumeNumber.GetHashCode() ^ ChapterNumber.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            var other = obj as SceneChapterMapping;

            if (object.ReferenceEquals(other, null))
            {
                return false;
            }

            return VolumeNumber == other.VolumeNumber && ChapterNumber == other.ChapterNumber && SearchMode == other.SearchMode;
        }
    }
}
