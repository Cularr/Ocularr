using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.Notifications.LANraragi
{
    public class LANraragiMetadataResource
    {
        [JsonProperty("arcid")]
        public string Id { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("tags")]
        public string Tags { get; set; }

        [JsonProperty("summary")]
        public string Summary { get; set; }
    }

    public class LANraragiTankoubonListResource
    {
        [JsonProperty("result")]
        public List<LANraragiTankoubonResource> Result { get; set; } = new();
    }

    public class LANraragiTankoubonResource
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("tags")]
        public string Tags { get; set; }

        [JsonProperty("archives")]
        public List<string> Archives { get; set; } = new();
    }

    public class LANraragiCreateTankoubonResource
    {
        [JsonProperty("tankoubon_id")]
        public string Id { get; set; }
    }
}
