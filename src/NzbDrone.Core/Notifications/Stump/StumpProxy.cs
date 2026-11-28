using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;

namespace NzbDrone.Core.Notifications.Stump
{
    public interface IStumpProxy
    {
        List<StumpLibraryResource> GetLibraries(StumpSettings settings);
        string FindSeriesId(StumpSettings settings, string path);
        void ScanSeries(StumpSettings settings, string seriesId);
        void ScanLibrary(StumpSettings settings, string libraryId);
        void ScanAllLibraries(StumpSettings settings);
    }

    public class StumpProxy : IStumpProxy
    {
        private const string LibrariesQuery = "query { libraries(pagination: { none: { unpaginated: true } }) { nodes { id name path config { libraryPattern } } } }";
        private const string SeriesByPathQuery = "query($path: String!) { series(filter: { path: { eq: $path } }, pagination: { none: { unpaginated: true } }) { nodes { id } } }";
        private const string ScanSeriesMutation = "mutation($id: ID!) { scanSeries(id: $id) }";
        private const string ScanLibraryMutation = "mutation($id: ID!) { scanLibrary(id: $id) }";
        private const string ScanAllLibrariesMutation = "mutation { scanAllLibraries }";

        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;

        public StumpProxy(IHttpClient httpClient, Logger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public List<StumpLibraryResource> GetLibraries(StumpSettings settings)
        {
            return Execute<StumpLibrariesResource>(settings, LibrariesQuery, null)?.Libraries?.Nodes ?? [];
        }

        public string FindSeriesId(StumpSettings settings, string path)
        {
            return Execute<StumpSeriesListResource>(settings, SeriesByPathQuery, new { path })?.Series?.Nodes?.FirstOrDefault()?.Id;
        }

        public void ScanSeries(StumpSettings settings, string seriesId)
        {
            _logger.Debug("Scanning Stump series: {0}", seriesId);
            Execute<object>(settings, ScanSeriesMutation, new { id = seriesId });
        }

        public void ScanLibrary(StumpSettings settings, string libraryId)
        {
            _logger.Debug("Scanning Stump library: {0}", libraryId);
            Execute<object>(settings, ScanLibraryMutation, new { id = libraryId });
        }

        public void ScanAllLibraries(StumpSettings settings)
        {
            _logger.Debug("Scanning all Stump libraries");
            Execute<object>(settings, ScanAllLibrariesMutation, null);
        }

        private T Execute<T>(StumpSettings settings, string query, object variables)
        {
            var request = new HttpRequestBuilder(settings.BaseUrl).Resource("/api/graphql").Build();
            request.Headers.ContentType = "application/json";
            request.Headers.Add("Authorization", $"Bearer {settings.ApiKey}");
            request.SetContent(new { query, variables }.ToJson());

            var response = _httpClient.Post<StumpResponse<T>>(request).Resource;

            if (response.Errors?.Any() == true)
            {
                throw new StumpException(response.Errors.Select(e => e.Message).Join(", "));
            }

            return response.Data;
        }
    }
}
