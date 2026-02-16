using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications.Emby
{
    public class MediaBrowserProxy
    {
        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;
        private readonly IExternalLinkService _externalLinkService;

        public MediaBrowserProxy(IHttpClient httpClient, Logger logger, IExternalLinkService externalLinkService)
        {
            _httpClient = httpClient;
            _logger = logger;
            _externalLinkService = externalLinkService;
        }

        public void TestConnection(MediaBrowserSettings settings)
        {
            var path = "/System/Configuration";
            var request = BuildRequest(path, settings).Build();

            var response = _httpClient.Get(request);
            _logger.Trace("Response: {0}", response.Content);
        }

        public void Notify(MediaBrowserSettings settings, string title, string message)
        {
            var path = "/Notifications/Admin";
            var request = BuildRequest(path, settings).Build();
            request.Headers.ContentType = "application/json";
            request.LogHttpError = false;

            request.SetContent(new
            {
                Name = title,
                Description = message,
                ImageUrl = "https://raw.github.com/Sonarr/Sonarr/develop/Logo/64.png"
            }.ToJson());

            ProcessRequest(request);
        }

        public HashSet<string> GetPaths(MediaBrowserSettings settings, Series series)
        {
            var path = "/Items";

            var request = BuildRequest(path, settings)
                .AddQueryParam("recursive", "true")
                .AddQueryParam("includeItemTypes", "Series")
                .AddQueryParam("fields", "Path,ProviderIds")
                .AddQueryParam("years", series.Year)
                .Build();

            try
            {
                var paths = ProcessGetRequest<MediaBrowserItems>(request).Items.GroupBy(item =>
                {
                    if (item is { ProviderIds.Baka: int bakaid } && bakaid != 0 && bakaid == series.BakaId)
                    {
                        return MediaBrowserMatchQuality.Id;
                    }

                    // TODO: Remap to Baka provided providers
                    var seriesImdbId = _externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId;
                    if (item is { ProviderIds.Imdb: string imdbid } && imdbid == seriesImdbId)
                    {
                        return MediaBrowserMatchQuality.Id;
                    }

                    var seriesTvMazeId = _externalLinkService.FindBySeriesIdAndName(series.Id, "TVMaze")?.ExternalId;
                    if (item is { ProviderIds.TvMaze: int tvmazeid } && tvmazeid != 0 && int.TryParse(seriesTvMazeId, out var tvMazeIdParsed) && tvmazeid == tvMazeIdParsed)
                    {
                        return MediaBrowserMatchQuality.Id;
                    }

                    var seriesTmdbId = _externalLinkService.FindBySeriesIdAndName(series.Id, "TMDB")?.ExternalId;
                    if (item is { ProviderIds.Tmdb: int tmdbid } && tmdbid != 0 && int.TryParse(seriesTmdbId, out var tmdbIdParsed) && tmdbid == tmdbIdParsed)
                    {
                        return MediaBrowserMatchQuality.Id;
                    }

                    var seriesTvRageId = _externalLinkService.FindBySeriesIdAndName(series.Id, "TVRage")?.ExternalId;
                    if (item is { ProviderIds.TvRage: int tvrageid } && tvrageid != 0 && int.TryParse(seriesTvRageId, out var tvRageIdParsed) && tvrageid == tvRageIdParsed)
                    {
                        return MediaBrowserMatchQuality.Id;
                    }

                    if (item is { Name: var name } && name == series.Title)
                    {
                        return MediaBrowserMatchQuality.Name;
                    }

                    return MediaBrowserMatchQuality.None;
                },
                    item => item.Path).OrderBy(group => (int)group.Key).First();

                if (paths.Key == MediaBrowserMatchQuality.None)
                {
                    _logger.Trace("Could not find series by name");

                    return new HashSet<string>();
                }

                _logger.Trace("Found series by name/id: {0}", string.Join(" ", paths));

                return paths.ToHashSet();
            }
            catch (InvalidOperationException)
            {
                _logger.Trace("Could not find series by name.");

                return new HashSet<string>();
            }
        }

        public void Update(MediaBrowserSettings settings, string seriesPath, string updateType)
        {
            var path = "/Library/Media/Updated";
            var request = BuildRequest(path, settings).Build();
            request.Headers.ContentType = "application/json";

            request.SetContent(new
            {
                Updates = new[]
                {
                    new
                    {
                        Path = seriesPath,
                        UpdateType = updateType
                    }
                }
            }.ToJson());

            ProcessRequest(request);
        }

        private T ProcessGetRequest<T>(HttpRequest request)
            where T : new()
        {
            var response = _httpClient.Get<T>(request);
            _logger.Trace("Response: {0}", response.Content);

            CheckForError(response);

            return response.Resource;
        }

        private string ProcessRequest(HttpRequest request)
        {
            var response = _httpClient.Post(request);
            _logger.Trace("Response: {0}", response.Content);

            CheckForError(response);

            return response.Content;
        }

        private string GetUrl(MediaBrowserSettings settings)
        {
            var scheme = settings.UseSsl ? "https" : "http";
            return $@"{scheme}://{settings.Address}";
        }

        private HttpRequestBuilder BuildRequest(string path, MediaBrowserSettings settings)
        {
            var url = GetUrl(settings);
            var request = new HttpRequestBuilder(url).Resource(path);

            request.Headers.Add("X-MediaBrowser-Token", settings.ApiKey);
            request.Headers.Add("Authorization", $"MediaBrowser Token=\"{settings.ApiKey}\"");

            return request;
        }

        private void CheckForError(HttpResponse response)
        {
            _logger.Debug("Looking for error in response: {0}", response);

            // TODO: actually check for the error
        }
    }
}
