using System.Collections.Generic;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists.Kitsu
{
    public class KitsuRequestGenerator : IImportListRequestGenerator
    {
        public const int PageSize = 500;
        private const int MaxPages = 2;

        public static readonly HttpAccept JsonApi = new HttpAccept("application/vnd.api+json");

        public KitsuSettings Settings { get; set; }
        public string UserId { get; set; }

        private static readonly Dictionary<KitsuStatus, string> StatusMapping = new Dictionary<KitsuStatus, string>
        {
            { KitsuStatus.Current, "current" },
            { KitsuStatus.Planned, "planned" },
            { KitsuStatus.Completed, "completed" },
            { KitsuStatus.OnHold, "on_hold" },
            { KitsuStatus.Dropped, "dropped" },
        };

        public virtual ImportListPageableRequestChain GetListItems()
        {
            var pageableReq = new ImportListPageableRequestChain();

            pageableReq.Add(GetSeriesRequests());

            return pageableReq;
        }

        private IEnumerable<ImportListRequest> GetSeriesRequests()
        {
            for (var page = 0; page < MaxPages; page++)
            {
                yield return GetSeriesRequest(page * PageSize);
            }
        }

        private ImportListRequest GetSeriesRequest(int offset)
        {
            var status = (KitsuStatus)Settings.ListStatus;
            var requestBuilder = new HttpRequestBuilder(Settings.BaseUrl.Trim());

            requestBuilder.Resource("library-entries");
            requestBuilder.AddQueryParam("filter[userId]", UserId);
            requestBuilder.AddQueryParam("filter[kind]", "manga");

            if (status != KitsuStatus.All && StatusMapping.TryGetValue(status, out var statusName))
            {
                requestBuilder.AddQueryParam("filter[status]", statusName);
            }

            requestBuilder.AddQueryParam("include", "manga");
            requestBuilder.AddQueryParam("fields[manga]", "canonicalTitle");
            requestBuilder.AddQueryParam("fields[libraryEntries]", "ratingTwenty,manga");
            requestBuilder.AddQueryParam("page[limit]", PageSize);
            requestBuilder.AddQueryParam("page[offset]", offset);
            requestBuilder.Accept(JsonApi);

            return new ImportListRequest(requestBuilder.Build());
        }
    }
}
