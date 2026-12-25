using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;

namespace NzbDrone.Core.Plugins.Sources.GitHub
{
    public interface IGitHubRepositoryProvider
    {
        ReleaseList GetReleases(string apiUrl, string owner, string name, string rateLimitKey, Func<HttpRequest, HttpResponse> execute);
    }

    public class GitHubRepositoryProvider : IGitHubRepositoryProvider
    {
        private const int ReleasesPerPage = 100;
        private const int MaxReleasePages = 10;

        private readonly IPluginSourceCache _cache;
        private readonly Logger _logger;

        public GitHubRepositoryProvider(IPluginSourceCache cache, Logger logger)
        {
            _cache = cache;
            _logger = logger;
        }

        public ReleaseList GetReleases(string apiUrl, string owner, string name, string rateLimitKey, Func<HttpRequest, HttpResponse> execute)
        {
            var host = new HttpUri(apiUrl).Host;

            if (_cache.IsRateLimited(rateLimitKey))
            {
                throw new PluginSourceException($"{host} rate limit reached, try again later");
            }

            var releases = new List<Release>();
            var paginated = false;
            var incomplete = true;

            for (var page = 1; page <= MaxReleasePages && incomplete; page++)
            {
                var url = new HttpUri($"{apiUrl}/repos/{owner}/{name}/releases").AddQueryParam("per_page", ReleasesPerPage).AddQueryParam("page", page);
                var response = Execute(execute, url.FullUri, rateLimitKey, host);

                if (response.HasHttpError)
                {
                    throw new PluginSourceException($"Unable to get releases for {owner}/{name}: {(int)response.StatusCode} {response.StatusCode}");
                }

                var items = Json.Deserialize<List<Release>>(response.Content) ?? new List<Release>();
                releases.AddRange(items);

                var link = response.Headers.GetSingleValue("Link");
                paginated |= link != null;

                incomplete = paginated ? link?.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase) == true : items.Count >= ReleasesPerPage;
            }

            if (incomplete)
            {
                _logger.Warn("{0}/{1} has more than {2} releases, only the newest were checked", owner, name, MaxReleasePages * ReleasesPerPage);
            }

            return new ReleaseList
            {
                Items = releases,
                Incomplete = incomplete,
                FullName = GetFullName(releases)
            };
        }

        private string GetFullName(List<Release> releases)
        {
            var url = releases.Select(r => r.HtmlUrl).FirstOrDefault(u => u.IsNotNullOrWhiteSpace());

            if (url == null || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            return segments.Length >= 2 ? $"{segments[0]}/{segments[1]}" : null;
        }

        private HttpRequest CreateRequest(string url)
        {
            var request = new HttpRequest(url);
            request.Headers.Accept = "application/vnd.github+json";
            request.Headers.Set("X-GitHub-Api-Version", "2022-11-28");

            return request;
        }

        private HttpResponse Execute(Func<HttpRequest, HttpResponse> execute, string url, string rateLimitKey, string host)
        {
            var response = execute(CreateRequest(url));

            if (_cache.CheckRateLimit(rateLimitKey, response))
            {
                throw new PluginSourceException($"{host} rate limit reached, try again later");
            }

            return response;
        }
    }
}
