using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists.Kitsu
{
    public class KitsuUsersResponse
    {
        [JsonProperty("data")]
        public List<KitsuResource> Data { get; set; }
    }

    public class KitsuLibraryResponse
    {
        [JsonProperty("data")]
        public List<KitsuLibraryEntry> Data { get; set; }

        [JsonProperty("included")]
        public List<KitsuManga> Included { get; set; }
    }

    public class KitsuResource
    {
        [JsonProperty("id")]
        public string Id { get; set; }
    }

    public class KitsuLibraryEntry
    {
        [JsonProperty("attributes")]
        public KitsuLibraryEntryAttributes Attributes { get; set; }

        [JsonProperty("relationships")]
        public KitsuLibraryEntryRelationships Relationships { get; set; }
    }

    public class KitsuLibraryEntryAttributes
    {
        [JsonProperty("ratingTwenty")]
        public int? RatingTwenty { get; set; }
    }

    public class KitsuLibraryEntryRelationships
    {
        [JsonProperty("manga")]
        public KitsuRelationship Manga { get; set; }
    }

    public class KitsuRelationship
    {
        [JsonProperty("data")]
        public KitsuResource Data { get; set; }
    }

    public class KitsuManga
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("attributes")]
        public KitsuMangaAttributes Attributes { get; set; }
    }

    public class KitsuMangaAttributes
    {
        [JsonProperty("canonicalTitle")]
        public string CanonicalTitle { get; set; }
    }
}
