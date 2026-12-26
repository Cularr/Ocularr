using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists
{
    public class ImportListAuthToken
    {
        [JsonProperty("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonProperty("access_token")]
        public string AccessToken { get; set; }

        [JsonProperty("refresh_token")]
        public string RefreshToken { get; set; }
    }
}
