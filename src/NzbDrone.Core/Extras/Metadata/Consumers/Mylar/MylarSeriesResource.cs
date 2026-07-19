using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Mylar
{
    public class MylarSeriesResource
    {
        [JsonProperty("version")]
        public string Version { get; set; }

        [JsonProperty("metadata")]
        public MylarSeriesMetadataResource Metadata { get; set; }
    }

    public class MylarSeriesMetadataResource
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("publisher")]
        public string Publisher { get; set; }

        [JsonProperty("imprint")]
        public string Imprint { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("comicid")]
        public int ComicId { get; set; }

        [JsonProperty("year")]
        public int Year { get; set; }

        [JsonProperty("description_text")]
        public string DescriptionText { get; set; }

        [JsonProperty("description_formatted")]
        public string DescriptionFormatted { get; set; }

        [JsonProperty("volume")]
        public int? Volume { get; set; }

        [JsonProperty("booktype")]
        public string BookType { get; set; }

        [JsonProperty("age_rating")]
        public string AgeRating { get; set; }

        [JsonProperty("collects")]
        public List<object> Collects { get; set; }

        [JsonProperty("comic_image")]
        public string ComicImage { get; set; }

        [JsonProperty("ComicImage")]
        public string LegacyComicImage { get; set; }

        [JsonProperty("total_issues")]
        public int TotalIssues { get; set; }

        [JsonProperty("publication_run")]
        public string PublicationRun { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }
    }
}
