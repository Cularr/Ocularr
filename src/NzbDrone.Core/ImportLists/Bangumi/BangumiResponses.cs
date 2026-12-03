using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists.Bangumi
{
    public class BangumiCollectionsResponse
    {
        [JsonProperty("data")]
        public List<BangumiCollection> Data { get; set; }
    }

    public class BangumiCollection
    {
        [JsonProperty("subject_id")]
        public int SubjectId { get; set; }

        [JsonProperty("subject")]
        public BangumiSubject Subject { get; set; }
    }

    public class BangumiIndexResponse
    {
        [JsonProperty("data")]
        public List<BangumiIndexSubject> Data { get; set; }
    }

    public class BangumiIndexSubject : BangumiSubject
    {
        [JsonProperty("id")]
        public int Id { get; set; }
    }

    public class BangumiSubject
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("name_cn")]
        public string NameCn { get; set; }
    }

    public class BangumiAuthToken
    {
        [JsonProperty("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonProperty("access_token")]
        public string AccessToken { get; set; }

        [JsonProperty("refresh_token")]
        public string RefreshToken { get; set; }
    }
}
