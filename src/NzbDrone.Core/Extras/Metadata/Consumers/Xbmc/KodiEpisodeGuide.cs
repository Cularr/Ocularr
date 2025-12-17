using System.Text.Json.Serialization;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Xbmc
{
    public class KodiEpisodeGuide
    {
        [JsonPropertyName("tvdb")]
        public string Tvdb { get; set; }

        [JsonPropertyName("tvmaze")]
        public string TvMaze { get; set; }

        [JsonPropertyName("tvrage")]
        public string TvRage { get; set; }

        [JsonPropertyName("tmdb")]
        public string Tmdb { get; set; }

        [JsonPropertyName("imdb")]
        public string Imdb { get; set; }

        public KodiEpisodeGuide()
        {
        }

        public KodiEpisodeGuide(Series series, IExternalLinkService externalLinkService)
        {
            Tvdb = series.TvdbId.ToString();
            TvMaze = externalLinkService.FindBySeriesIdAndName(series.Id, "TVMaze")?.ExternalId;
            TvRage = externalLinkService.FindBySeriesIdAndName(series.Id, "TVRage")?.ExternalId;
            Tmdb = externalLinkService.FindBySeriesIdAndName(series.Id, "TMDB")?.ExternalId;
            Imdb = externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId;
        }
    }
}
