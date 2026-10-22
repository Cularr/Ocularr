using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists.Comick
{
    public class ComickRequestGenerator : IImportListRequestGenerator
    {
        public const int PageSize = 100;
        private const int MaxPages = 300;

        public ComickSettings Settings { get; set; }
        public Func<string> NextCursor { get; set; }

        public virtual ImportListPageableRequestChain GetListItems()
        {
            var pageableReq = new ImportListPageableRequestChain();

            pageableReq.Add(GetSeriesRequests());

            return pageableReq;
        }

        private IEnumerable<ImportListRequest> GetSeriesRequests()
        {
            var cursors = new HashSet<string>();

            yield return GetSeriesRequest(null);

            for (var page = 2; page <= MaxPages; page++)
            {
                var cursor = NextCursor?.Invoke();

                if (cursor.IsNullOrWhiteSpace() || !cursors.Add(cursor))
                {
                    yield break;
                }

                yield return GetSeriesRequest(cursor);
            }
        }

        private ImportListRequest GetSeriesRequest(string cursor)
        {
            var status = (ComickStatus)Settings.ListStatus;
            var requestBuilder = new HttpRequestBuilder(Settings.BaseUrl.Trim());

            requestBuilder.Resource("integrations/v1/me/library");
            requestBuilder.AddQueryParam("media_type", "manga");
            requestBuilder.AddQueryParam("limit", PageSize);
            requestBuilder.Accept(HttpAccept.Json);

            if (status != ComickStatus.All)
            {
                requestBuilder.AddQueryParam("status", (int)status);
            }

            if (cursor.IsNotNullOrWhiteSpace())
            {
                requestBuilder.AddQueryParam("cursor", cursor);
            }

            var httpReq = new ImportListRequest(requestBuilder.Build());

            httpReq.HttpRequest.Headers.Add("Authorization", $"Bearer {Settings.AccessToken}");

            return httpReq;
        }
    }
}
