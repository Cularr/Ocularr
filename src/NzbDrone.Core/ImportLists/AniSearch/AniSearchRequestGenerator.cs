using System.Collections.Generic;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists.AniSearch
{
    public class AniSearchRequestGenerator : IImportListRequestGenerator
    {
        public AniSearchSettings Settings { get; set; }

        public virtual ImportListPageableRequestChain GetListItems()
        {
            var pageableReq = new ImportListPageableRequestChain();

            pageableReq.Add(GetSeriesRequest());

            return pageableReq;
        }

        private IEnumerable<ImportListRequest> GetSeriesRequest()
        {
            var requestBuilder = new HttpRequestBuilder(Settings.BaseUrl.Trim());

            requestBuilder.Resource("my/manga/ratings");
            requestBuilder.Accept(HttpAccept.Json);

            var httpReq = new ImportListRequest(requestBuilder.Build());

            httpReq.HttpRequest.Headers.Add("Authorization", $"Bearer {Settings.AccessToken}");

            yield return httpReq;
        }
    }
}
