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

    public class AniSearchAuthToken
    {
        [JsonProperty("token_type")]
        public string TokenType { get; set; }

        [JsonProperty("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonProperty("access_token")]
        public string AccessToken { get; set; }

        [JsonProperty("refresh_token")]
        public string RefreshToken { get; set; }
    }
}
