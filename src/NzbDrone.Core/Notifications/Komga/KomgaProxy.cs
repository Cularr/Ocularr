using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications.Komga
{
    public interface IKomgaProxy
    {
        List<KomgaLibraryResource> GetLibraries(KomgaSettings settings);
        void ScanLibrary(KomgaSettings settings, string libraryId);
        KomgaSeriesResource FindSeries(KomgaSettings settings, Series series);
    }

    public class KomgaProxy : IKomgaProxy
    {
        private readonly IHttpClient _httpClient;
        private readonly IExternalLinkService _externalLinkService;
        private readonly Logger _logger;

        public KomgaProxy(IHttpClient httpClient, IExternalLinkService externalLinkService, Logger logger)
        {
            _httpClient = httpClient;
            _externalLinkService = externalLinkService;
            _logger = logger;
        }

        public List<KomgaLibraryResource> GetLibraries(KomgaSettings settings)
        {
            var request = BuildRequest("/api/v1/libraries", settings);
            var response = _httpClient.Get<List<KomgaLibraryResource>>(request);
            _logger.Trace("Komga libraries response: {0}", response.Content);
            return response.Resource ?? [];
        }

        public void ScanLibrary(KomgaSettings settings, string libraryId)
        {
            var request = BuildRequest($"/api/v1/libraries/{libraryId}/scan", settings);
            request.Headers.ContentType = "application/json";

            _logger.Debug("Scanning Komga library: {0}", libraryId);
            _httpClient.Post(request);
        }

        public KomgaSeriesResource FindSeries(KomgaSettings settings, Series series)
        {
            var scheme = settings.UseSsl ? "https" : "http";
            var baseUrl = $"{scheme}://{settings.Host}:{settings.Port}{settings.UrlBase}";

            var request = new HttpRequestBuilder(baseUrl)
                .Resource("/api/v1/series")
                .AddQueryParam("search", series.Title)
                .AddQueryParam("size", "50")
                .Build();

            if (settings.ApiKey.IsNotNullOrWhiteSpace())
            {
                request.Headers.Add("X-API-Key", settings.ApiKey);
            }

            var response = _httpClient.Get<KomgaPageResource<KomgaSeriesResource>>(request);

            if (response.Resource?.Content == null || response.Resource.Content.Empty())
            {
                _logger.Trace("No series found in Komga matching: {0}", series.Title);
                return null;
            }

            foreach (var komgaSeries in response.Resource.Content)
            {
                if (komgaSeries.Metadata?.Links == null)
                {
                    continue;
                }

                var bakaLink = komgaSeries.Metadata.Links.FirstOrDefault(l =>
                    l.Label != null && l.Label.Contains("Baka", StringComparison.OrdinalIgnoreCase));

                if (bakaLink != null)
                {
                    var bakaId = ExtractIdFromUrl(bakaLink.Url);
                    if (bakaId == series.BakaId.ToString())
                    {
                        _logger.Trace("Matched series by BakaId: {0}", series.Title);
                        return komgaSeries;
                    }
                }

                var malLink = komgaSeries.Metadata.Links.FirstOrDefault(l =>
                    l.Label != null && l.Label.Contains("MyAnimeList", StringComparison.OrdinalIgnoreCase));

                if (malLink != null)
                {
                    var seriesMalId = _externalLinkService.FindBySeriesIdAndName(series.Id, "MyAnimeList")?.ExternalId;
                    if (seriesMalId != null && ExtractIdFromUrl(malLink.Url) == seriesMalId)
                    {
                        _logger.Trace("Matched series by MyAnimeList ID: {0}", series.Title);
                        return komgaSeries;
                    }
                }

                var aniListLink = komgaSeries.Metadata.Links.FirstOrDefault(l =>
                    l.Label != null && l.Label.Contains("AniList", StringComparison.OrdinalIgnoreCase));

                if (aniListLink != null)
                {
                    var seriesAniListId = _externalLinkService.FindBySeriesIdAndName(series.Id, "AniList")?.ExternalId;
                    if (seriesAniListId != null && ExtractIdFromUrl(aniListLink.Url) == seriesAniListId)
                    {
                        _logger.Trace("Matched series by AniList ID: {0}", series.Title);
                        return komgaSeries;
                    }
                }

                var muLink = komgaSeries.Metadata.Links.FirstOrDefault(l =>
                    l.Label != null && l.Label.Contains("MangaUpdates", StringComparison.OrdinalIgnoreCase));

                if (muLink != null)
                {
                    var seriesMuId = _externalLinkService.FindBySeriesIdAndName(series.Id, "MangaUpdates")?.ExternalId;
                    if (seriesMuId != null && ExtractIdFromUrl(muLink.Url) == seriesMuId)
                    {
                        _logger.Trace("Matched series by MangaUpdates ID: {0}", series.Title);
                        return komgaSeries;
                    }
                }
            }

            var nameMatch = response.Resource.Content.FirstOrDefault(s =>
                string.Equals(s.Name, series.Title, StringComparison.OrdinalIgnoreCase));

            if (nameMatch != null)
            {
                _logger.Trace("Matched series by name: {0}", series.Title);
                return nameMatch;
            }

            return null;
        }

        private string ExtractIdFromUrl(string url)
        {
            if (url.IsNullOrWhiteSpace())
            {
                return null;
            }

            var parts = url.TrimEnd('/').Split('/');
            return parts.LastOrDefault();
        }

        private HttpRequest BuildRequest(string path, KomgaSettings settings)
        {
            var scheme = settings.UseSsl ? "https" : "http";
            var baseUrl = $"{scheme}://{settings.Host}:{settings.Port}{settings.UrlBase}";

            var request = new HttpRequestBuilder(baseUrl)
                .Resource(path)
                .Build();

            if (settings.ApiKey.IsNotNullOrWhiteSpace())
            {
                request.Headers.Add("X-API-Key", settings.ApiKey);
            }

            return request;
        }
    }
}
