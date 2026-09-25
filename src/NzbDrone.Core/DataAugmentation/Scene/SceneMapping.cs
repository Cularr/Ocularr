using Newtonsoft.Json;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.DataAugmentation.Scene
{
    public class SceneMapping : ModelBase
    {
        public string MappingId { get; set; }
        public string Title { get; set; }
        public string ParseTerm { get; set; }

        [JsonProperty("searchTitle")]
        public string SearchTerm { get; set; }

        public int BakaId { get; set; }

        [JsonProperty("volume")]
        public int? VolumeNumber { get; set; }

        public int? SceneVolumeNumber { get; set; }

        public SearchMode? SearchMode { get; set; }
        public string Comment { get; set; }

        public string FilterRegex { get; set; }

        public string ProviderName { get; set; }

        public TitleType TitleType { get; set; }
    }
}
