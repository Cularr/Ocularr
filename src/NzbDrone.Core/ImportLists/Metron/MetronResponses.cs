using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists.Metron
{
    public class MetronPage<T>
    {
        [JsonProperty("count")]
        public int Count { get; set; }

        [JsonProperty("next")]
        public string Next { get; set; }

        [JsonProperty("results")]
        public List<T> Results { get; set; }
    }

    public class MetronPullListEntry
    {
        [JsonProperty("series")]
        public MetronPullListSeries Series { get; set; }
    }

    public class MetronPullListSeries
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("series")]
        public string Name { get; set; }

        [JsonProperty("year_began")]
        public int YearBegan { get; set; }
    }

    public class MetronCollectionEntry
    {
        [JsonProperty("issue")]
        public MetronCollectionIssue Issue { get; set; }
    }

    public class MetronCollectionIssue
    {
        [JsonProperty("series")]
        public MetronIssueSeries Series { get; set; }
    }

    public class MetronIssueSeries
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("year_began")]
        public int YearBegan { get; set; }
    }
}
