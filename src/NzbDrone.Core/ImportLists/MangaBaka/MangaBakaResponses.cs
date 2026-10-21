using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists.MangaBaka
{
    public class MangaBakaLibraryResponse
    {
        [JsonProperty("data")]
        public List<MangaBakaLibraryEntry> Entries { get; set; }
    }

    public class MangaBakaLibraryEntry
    {
        [JsonProperty("series_id")]
        public int SeriesId { get; set; }

        [JsonProperty("Series")]
        public MangaBakaSeries Series { get; set; }
    }

    public class MangaBakaSeries
    {
        public int Id { get; set; }
        public string Title { get; set; }
    }

    public class MangaBakaAuthToken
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
