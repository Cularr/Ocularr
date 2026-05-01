using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.Notifications.Komga
{
    public class KomgaPageResource<T>
    {
        [JsonProperty("content")]
        public List<T> Content { get; set; }

        [JsonProperty("totalElements")]
        public int TotalElements { get; set; }

        [JsonProperty("totalPages")]
        public int TotalPages { get; set; }

        [JsonProperty("number")]
        public int Number { get; set; }

        [JsonProperty("size")]
        public int Size { get; set; }
    }

    public class KomgaLibraryResource
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("root")]
        public string Root { get; set; }

        [JsonProperty("unavailable")]
        public bool Unavailable { get; set; }
    }

    public class KomgaSeriesResource
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("libraryId")]
        public string LibraryId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("booksCount")]
        public int BooksCount { get; set; }

        [JsonProperty("metadata")]
        public KomgaSeriesMetadataResource Metadata { get; set; }
    }

    public class KomgaSeriesMetadataResource
    {
        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("titleSort")]
        public string TitleSort { get; set; }

        [JsonProperty("links")]
        public List<KomgaWebLinkResource> Links { get; set; }
    }

    public class KomgaWebLinkResource
    {
        [JsonProperty("label")]
        public string Label { get; set; }

        [JsonProperty("url")]
        public string Url { get; set; }
    }
}
