using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookSeries
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string TitleSlug { get; set; }
        public string Path { get; set; }
        public int TvdbId { get; set; }
        public int TvMazeId { get; set; }
        public int TmdbId { get; set; }
        public string ImdbId { get; set; }
        public HashSet<int> MalIds { get; set; }
        public HashSet<int> AniListIds { get; set; }
        public Order Ordering { get; set; }
        public int Year { get; set; }
        public List<string> Genres { get; set; }
        public List<WebhookImage> Images { get; set; }
        public List<string> Tags { get; set; }
        public Language OriginalLanguage { get; set; }
        public string OriginalCountry { get; set; }

        public WebhookSeries()
        {
        }

        public WebhookSeries(Series series, List<ExternalLink> externalLinks, List<string> tags)
        {
            Id = series.Id;
            Title = series.Title;
            TitleSlug = series.TitleSlug;
            Path = series.Path;
            TvdbId = series.TvdbId;
            TvMazeId = int.TryParse(externalLinks.FirstOrDefault(l => l.Name == "TVMaze")?.ExternalId, out var tvMazeId) ? tvMazeId : 0;
            TmdbId = int.TryParse(externalLinks.FirstOrDefault(l => l.Name == "TMDB")?.ExternalId, out var tmdbId) ? tmdbId : 0;
            ImdbId = externalLinks.FirstOrDefault(l => l.Name == "IMDb")?.ExternalId;

            MalIds = new HashSet<int>();

            foreach (var link in externalLinks)
            {
                if (link.Name.EqualsIgnoreCase("MyAnimeList") && int.TryParse(link.ExternalId, out var malId))
                {
                    MalIds.Add(malId);
                }
            }

            AniListIds = new HashSet<int>();

            foreach (var link in externalLinks)
            {
                if (link.Name.EqualsIgnoreCase("AniList") && int.TryParse(link.ExternalId, out var aniListId))
                {
                    AniListIds.Add(aniListId);
                }
            }

            Ordering = series.Ordering;
            Year = series.Year;
            Genres = series.Genres;
            Images = series.Images.Select(i => new WebhookImage(i)).ToList();
            Tags = tags;
            OriginalLanguage = series.OriginalLanguage;
            OriginalCountry = series.OriginalCountry;
        }
    }
}
