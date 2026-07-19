using System.Collections.Generic;
using NLog;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;

namespace NzbDrone.Core.Notifications.Kavita
{
    public interface IKavitaProxy
    {
        KavitaUserResource Authenticate(KavitaSettings settings);
        List<KavitaLibraryResource> GetLibraries(KavitaSettings settings, string token);
        void ScanFolder(KavitaSettings settings, string folderPath);
        void ScanAllLibraries(KavitaSettings settings, string token);
    }

    public class KavitaProxy : IKavitaProxy
    {
        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;

        public KavitaProxy(IHttpClient httpClient, Logger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public KavitaUserResource Authenticate(KavitaSettings settings)
        {
            var request = new HttpRequestBuilder(settings.BaseUrl)
                .Resource("/api/Plugin/authenticate")
                .AddQueryParam("apiKey", settings.ApiKey)
                .AddQueryParam("pluginName", BuildInfo.AppName)
                .Build();

            return _httpClient.Post<KavitaUserResource>(request).Resource;
        }

        public List<KavitaLibraryResource> GetLibraries(KavitaSettings settings, string token)
        {
            var request = BuildRequest(settings, "/api/Library/list", token);
            return _httpClient.Get<List<KavitaLibraryResource>>(request).Resource ?? [];
        }

        public void ScanFolder(KavitaSettings settings, string folderPath)
        {
            var request = BuildRequest(settings, "/api/Library/scan-folder", null);
            request.Headers.ContentType = "application/json";
            request.SetContent(new { apiKey = settings.ApiKey, folderPath, abortOnNoSeriesMatch = false }.ToJson());

            _logger.Debug("Scanning Kavita folder: {0}", folderPath);
            _httpClient.Post(request);
        }

        public void ScanAllLibraries(KavitaSettings settings, string token)
        {
            var request = BuildRequest(settings, "/api/Library/scan-all", token);

            _logger.Debug("Scanning all Kavita libraries");
            _httpClient.Post(request);
        }

        private static HttpRequest BuildRequest(KavitaSettings settings, string resource, string token)
        {
            var request = new HttpRequestBuilder(settings.BaseUrl).Resource(resource).Build();

            if (token != null)
            {
                request.Headers.Add("Authorization", $"Bearer {token}");
            }

            return request;
        }
    }
}
