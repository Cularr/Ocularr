using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.ImportLists.Comick
{
    public class ComickLibraryResponse
    {
        [JsonProperty("data")]
        public List<ComickLibraryEntry> Data { get; set; }

        [JsonProperty("next_cursor")]
        public string NextCursor { get; set; }
    }

    public class ComickLibraryEntry
    {
        [JsonProperty("hid")]
        public string Hid { get; set; }

        [JsonProperty("title")]
        public string Title { get; set; }

        [JsonProperty("rating")]
        public decimal? Rating { get; set; }
    }

    public class ComickTitleResponse
    {
        [JsonProperty("data")]
        public ComickTitle Data { get; set; }
    }

    public class ComickTitle
    {
        [JsonProperty("hid")]
        public string Hid { get; set; }

        [JsonProperty("external_ids")]
        public ComickExternalIds ExternalIds { get; set; }
    }

    public class ComickExternalIds
    {
        [JsonProperty("anilist")]
        public string AniList { get; set; }

        [JsonProperty("myanimelist")]
        public string MyAnimeList { get; set; }

        [JsonProperty("mangabaka")]
        public string MangaBaka { get; set; }

        [JsonProperty("mangaupdates")]
        public string MangaUpdates { get; set; }
    }

    public class ComickAuthToken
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
