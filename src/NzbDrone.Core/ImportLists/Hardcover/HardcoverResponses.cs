using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public class HardcoverResponse
    {
        [JsonProperty("data")]
        public HardcoverData Data { get; set; }

        [JsonProperty("errors")]
        public List<HardcoverError> Errors { get; set; }
    }

    public class HardcoverError
    {
        [JsonProperty("message")]
        public string Message { get; set; }
    }

    public class HardcoverData
    {
        [JsonProperty("me")]
        public List<HardcoverUser> Me { get; set; }
    }

    public class HardcoverUser
    {
        [JsonProperty("user_books")]
        public List<HardcoverUserBook> UserBooks { get; set; }
    }

    public class HardcoverUserBook
    {
        [JsonProperty("book")]
        public HardcoverBook Book { get; set; }
    }

    public class HardcoverBook
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("slug")]
        public string Slug { get; set; }

        [JsonProperty("release_year")]
        public int? ReleaseYear { get; set; }

        [JsonProperty("book_series")]
        public List<HardcoverBookSeries> BookSeries { get; set; }
    }

    public class HardcoverBookSeries
    {
        [JsonProperty("featured")]
        public bool Featured { get; set; }

        [JsonProperty("series")]
        public HardcoverSeries Series { get; set; }
    }

    public class HardcoverSeries
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("slug")]
        public string Slug { get; set; }

        [JsonProperty("identifiers")]
        public JToken Identifiers { get; set; }
    }

    public class HardcoverAuthToken
    {
        [JsonProperty("token_type")]
        public string TokenType { get; set; }

        [JsonProperty("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonProperty("access_token")]
        public string AccessToken { get; set; }

        [JsonProperty("refresh_token")]
        public string RefreshToken { get; set; }
    }
}
