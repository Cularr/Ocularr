using Newtonsoft.Json;

namespace NzbDrone.Core.Notifications.Kavita
{
    public class KavitaUserResource
    {
        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("token")]
        public string Token { get; set; }

        [JsonProperty("kavitaVersion")]
        public string KavitaVersion { get; set; }
    }

    public class KavitaLibraryResource
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }
}
