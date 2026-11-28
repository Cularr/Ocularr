using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.Notifications.Stump
{
    public class StumpResponse<T>
    {
        [JsonProperty("data")]
        public T Data { get; set; }

        [JsonProperty("errors")]
        public List<StumpErrorResource> Errors { get; set; }
    }

    public class StumpErrorResource
    {
        [JsonProperty("message")]
        public string Message { get; set; }
    }

    public class StumpNodesResource<T>
    {
        [JsonProperty("nodes")]
        public List<T> Nodes { get; set; }
    }

    public class StumpLibrariesResource
    {
        [JsonProperty("libraries")]
        public StumpNodesResource<StumpLibraryResource> Libraries { get; set; }
    }

    public class StumpSeriesListResource
    {
        [JsonProperty("series")]
        public StumpNodesResource<StumpSeriesResource> Series { get; set; }
    }

    public class StumpLibraryResource
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("path")]
        public string Path { get; set; }

        [JsonProperty("config")]
        public StumpLibraryConfigResource Config { get; set; }
    }

    public class StumpLibraryConfigResource
    {
        [JsonProperty("libraryPattern")]
        public string LibraryPattern { get; set; }
    }

    public class StumpSeriesResource
    {
        [JsonProperty("id")]
        public string Id { get; set; }
    }
}
