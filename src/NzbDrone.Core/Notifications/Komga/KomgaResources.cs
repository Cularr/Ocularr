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

    public record KomgaLibraryResource(
        [property: JsonProperty("id")] string Id,
        [property: JsonProperty("name")] string Name,
        [property: JsonProperty("root")] string Root,
        [property: JsonProperty("unavailable")] bool Unavailable);

    public record KomgaSeriesResource(
        [property: JsonProperty("id")] string Id,
        [property: JsonProperty("libraryId")] string LibraryId,
        [property: JsonProperty("name")] string Name,
        [property: JsonProperty("booksCount")] int BooksCount,
        [property: JsonProperty("metadata")] KomgaSeriesMetadataResource Metadata);

    public record KomgaSeriesMetadataResource(
        [property: JsonProperty("title")] string Title,
        [property: JsonProperty("titleSort")] string TitleSort,
        [property: JsonProperty("links")] List<KomgaWebLinkResource> Links);

    public record KomgaWebLinkResource(
        [property: JsonProperty("label")] string Label,
        [property: JsonProperty("url")] string Url);
}
