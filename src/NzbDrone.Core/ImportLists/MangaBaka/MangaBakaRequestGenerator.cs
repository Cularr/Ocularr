using System.Collections.Generic;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists.MangaBaka
{
    public class MangaBakaRequestGenerator : IImportListRequestGenerator
    {
        public const int PageSize = 100;
        private const int MaxPages = 10;

        public MangaBakaSettings Settings { get; set; }

        private static readonly Dictionary<MangaBakaStatus, string> StatusMapping = new Dictionary<MangaBakaStatus, string>
        {
            { MangaBakaStatus.Reading, "reading" },
            { MangaBakaStatus.PlanToRead, "plan_to_read" },
            { MangaBakaStatus.Considering, "considering" },
            { MangaBakaStatus.Rereading, "rereading" },
            { MangaBakaStatus.Paused, "paused" },
            { MangaBakaStatus.Completed, "completed" },
            { MangaBakaStatus.Dropped, "dropped" },
        };

        public virtual ImportListPageableRequestChain GetListItems()
        {
            var pageableReq = new ImportListPageableRequestChain();

            pageableReq.Add(GetSeriesRequests());

            return pageableReq;
        }

        private IEnumerable<ImportListRequest> GetSeriesRequests()
        {
            for (var page = 1; page <= MaxPages; page++)
            {
                yield return GetSeriesRequest(page);
            }
        }

        private ImportListRequest GetSeriesRequest(int page)
        {
            var status = (MangaBakaStatus)Settings.ListStatus;
            var requestBuilder = new HttpRequestBuilder(Settings.BaseUrl.Trim());

            requestBuilder.Resource("v1/my/library");
            requestBuilder.AddQueryParam("limit", PageSize);
            requestBuilder.AddQueryParam("page", page);
            requestBuilder.Accept(HttpAccept.Json);

            if (status != MangaBakaStatus.All && StatusMapping.TryGetValue(status, out var statusName))
            {
                requestBuilder.AddQueryParam("state", statusName);
            }

            if (Settings.MinimumRating > 0)
            {
                requestBuilder.AddQueryParam("library_rating_lower", Settings.MinimumRating);
            }

            var httpReq = new ImportListRequest(requestBuilder.Build());

            httpReq.HttpRequest.Headers.Add("Authorization", $"Bearer {Settings.AccessToken}");

            return httpReq;
        }
    }
}
