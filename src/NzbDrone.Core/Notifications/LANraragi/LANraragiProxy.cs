using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;

namespace NzbDrone.Core.Notifications.LANraragi
{
    public interface ILANraragiProxy
    {
        void Test(LANraragiSettings settings);
        LANraragiMetadataResource GetMetadata(LANraragiSettings settings, string archiveId);
        void UpdateMetadata(LANraragiSettings settings, string archiveId, string title, string tags, string summary);
        List<LANraragiTankoubonResource> GetTankoubons(LANraragiSettings settings);
        string CreateTankoubon(LANraragiSettings settings, string name, string tags);
        void UpdateTankoubonArchives(LANraragiSettings settings, string tankoubonId, List<string> archiveIds);
        void CleanDatabase(LANraragiSettings settings);
        void Rescan(LANraragiSettings settings);
    }

    public class LANraragiProxy : ILANraragiProxy
    {
        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;

        public LANraragiProxy(IHttpClient httpClient, Logger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public void Test(LANraragiSettings settings)
        {
            _httpClient.Execute(BuildRequest(settings, "/api/shinobu", HttpMethod.Get).Build());
        }

        public LANraragiMetadataResource GetMetadata(LANraragiSettings settings, string archiveId)
        {
            var request = BuildRequest(settings, $"/api/archives/{archiveId}/metadata", HttpMethod.Get).Build();
            request.SuppressHttpErrorStatusCodes = new[] { HttpStatusCode.BadRequest };

            var response = _httpClient.Execute(request);

            return response.StatusCode == HttpStatusCode.OK ? Json.Deserialize<LANraragiMetadataResource>(response.Content) : null;
        }

        public void UpdateMetadata(LANraragiSettings settings, string archiveId, string title, string tags, string summary)
        {
            var builder = BuildRequest(settings, $"/api/archives/{archiveId}/metadata", HttpMethod.Put)
                .AddFormParameter("tags", tags);

            if (title != null)
            {
                builder.AddFormParameter("title", title);
            }

            if (summary != null)
            {
                builder.AddFormParameter("summary", summary);
            }

            _logger.Debug("Updating LANraragi metadata of archive {0}", archiveId);
            _httpClient.Execute(builder.Build());
        }

        public List<LANraragiTankoubonResource> GetTankoubons(LANraragiSettings settings)
        {
            var request = BuildRequest(settings, "/api/tankoubons", HttpMethod.Get)
                .AddQueryParam("page", -1)
                .Build();

            return Json.Deserialize<LANraragiTankoubonListResource>(_httpClient.Execute(request).Content)?.Result ?? new List<LANraragiTankoubonResource>();
        }

        public string CreateTankoubon(LANraragiSettings settings, string name, string tags)
        {
            var request = BuildRequest(settings, "/api/tankoubons", HttpMethod.Put)
                .AddFormParameter("name", name)
                .Build();

            _logger.Debug("Creating LANraragi tankoubon {0}", name);

            var id = Json.Deserialize<LANraragiCreateTankoubonResource>(_httpClient.Execute(request).Content).Id;

            var tagRequest = BuildRequest(settings, $"/api/tankoubons/{id}", HttpMethod.Put).Build();
            tagRequest.Headers.ContentType = "application/json";
            tagRequest.SetContent(new { metadata = new { tags } }.ToJson());
            _httpClient.Execute(tagRequest);

            return id;
        }

        public void UpdateTankoubonArchives(LANraragiSettings settings, string tankoubonId, List<string> archiveIds)
        {
            var request = BuildRequest(settings, $"/api/tankoubons/{tankoubonId}", HttpMethod.Put).Build();
            request.Headers.ContentType = "application/json";
            request.SetContent(new { archives = archiveIds }.ToJson());

            _logger.Debug("Updating archives of LANraragi tankoubon {0}", tankoubonId);
            _httpClient.Execute(request);
        }

        public void CleanDatabase(LANraragiSettings settings)
        {
            _logger.Debug("Cleaning LANraragi database");
            _httpClient.Execute(BuildRequest(settings, "/api/database/clean", HttpMethod.Post).Build());
        }

        public void Rescan(LANraragiSettings settings)
        {
            _logger.Debug("Rescanning LANraragi content folder");
            _httpClient.Execute(BuildRequest(settings, "/api/shinobu/rescan", HttpMethod.Post).Build());
        }

        private static HttpRequestBuilder BuildRequest(LANraragiSettings settings, string resource, HttpMethod method)
        {
            var builder = new HttpRequestBuilder(settings.BaseUrl)
                .Resource(resource)
                .Accept(HttpAccept.Json)
                .SetHeader("Authorization", $"Bearer {Convert.ToBase64String(Encoding.UTF8.GetBytes(settings.ApiKey))}");

            builder.Method = method;

            return builder;
        }
    }
}
