using System.Collections.Generic;
using System.Net.Http;
using Newtonsoft.Json;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;

namespace NzbDrone.Core.ImportLists.MangaUpdates
{
    public class MangaUpdatesRequestGenerator : IImportListRequestGenerator
    {
        private const int PageSize = 1000;

        public MangaUpdatesSettings Settings { get; set; }
        public string SessionToken { get; set; }

        public virtual ImportListPageableRequestChain GetListItems()
        {
            var pageableReq = new ImportListPageableRequestChain();

            pageableReq.Add(GetSeriesRequest());

            return pageableReq;
        }

        private IEnumerable<ImportListRequest> GetSeriesRequest()
        {
            var requestBuilder = new HttpRequestBuilder(Settings.BaseUrl.Trim());

            requestBuilder.Resource($"lists/{Settings.ListId}/search");
            requestBuilder.Accept(HttpAccept.Json);

            var httpReq = new ImportListRequest(requestBuilder.Build());

            httpReq.HttpRequest.Method = HttpMethod.Post;
            httpReq.HttpRequest.Headers.ContentType = "application/json";
            httpReq.HttpRequest.Headers.Add("Authorization", $"Bearer {SessionToken}");
            httpReq.HttpRequest.SetContent(new { page = 1, perpage = PageSize }.ToJson(Formatting.None));

            yield return httpReq;
        }
    }
}
