using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists.MangaUpdates
{
    public class MangaUpdatesLoginResponse
    {
        [JsonProperty("context")]
        public MangaUpdatesLoginContext Context { get; set; }
    }

    public class MangaUpdatesLoginContext
    {
        [JsonProperty("session_token")]
        public string SessionToken { get; set; }
    }

    public class MangaUpdatesListResponse
    {
        [JsonProperty("results")]
        public List<MangaUpdatesListResult> Results { get; set; }
    }

    public class MangaUpdatesListResult
    {
        [JsonProperty("record")]
        public MangaUpdatesListRecord Record { get; set; }

        [JsonProperty("metadata")]
        public MangaUpdatesListMetadata Metadata { get; set; }
    }

    public class MangaUpdatesListRecord
    {
        [JsonProperty("series")]
        public MangaUpdatesSeries Series { get; set; }
    }

    public class MangaUpdatesSeries
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }
    }

    public class MangaUpdatesListMetadata
    {
        [JsonProperty("user_rating")]
        public decimal? UserRating { get; set; }
    }
}
