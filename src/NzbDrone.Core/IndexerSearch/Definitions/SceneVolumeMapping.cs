using System.Collections.Generic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SceneVolumeMapping
    {
        public List<Episode> Episodes { get; set; }
        public SceneEpisodeMapping EpisodeMapping { get; set; }
        public SearchMode SearchMode { get; set; }
        public List<string> SceneTitles { get; set; }
        public List<string> VolumeSceneTitles { get; set; }
        public int VolumeNumber { get; set; }

        public override int GetHashCode()
        {
            return SearchMode.GetHashCode() ^ VolumeNumber.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            var other = obj as SceneVolumeMapping;

            if (object.ReferenceEquals(other, null))
            {
                return false;
            }

            return VolumeNumber == other.VolumeNumber && SearchMode == other.SearchMode;
        }
    }
}
