using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists.AniSearch
{
    public class AniSearchRating
    {
        [JsonProperty("id-anisearch")]
        public int AniSearchId { get; set; }

        [JsonProperty("id-myanimelist")]
        public int? MyAnimeListId { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }
    }
}
