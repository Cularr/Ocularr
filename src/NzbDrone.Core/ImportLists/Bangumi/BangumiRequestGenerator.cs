using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists.Bangumi
{
    public class BangumiRequestGenerator : IImportListRequestGenerator
    {
        public const int PageSize = 50;
        private const int MaxPages = 20;
        private const int BookSubjectType = 1;

        public BangumiSettings Settings { get; set; }

        public virtual ImportListPageableRequestChain GetListItems()
        {
            var pageableReq = new ImportListPageableRequestChain();

            pageableReq.Add(GetCollectionRequests());

            return pageableReq;
        }

        private IEnumerable<ImportListRequest> GetCollectionRequests()
        {
            for (var page = 0; page < MaxPages; page++)
            {
                yield return GetCollectionRequest(page * PageSize);
            }
        }

        private ImportListRequest GetCollectionRequest(int offset)
        {
            var status = (BangumiStatus)Settings.ListStatus;
            var requestBuilder = new HttpRequestBuilder(Settings.BaseUrl.Trim());

            if ((BangumiListType)Settings.ListType == BangumiListType.Index)
            {
                requestBuilder.Resource($"indices/{Settings.IndexId}/subjects");
                requestBuilder.AddQueryParam("type", BookSubjectType);
            }
            else
            {
                requestBuilder.Resource($"users/{Uri.EscapeDataString(Settings.Username.Trim())}/collections");
                requestBuilder.AddQueryParam("subject_type", BookSubjectType);

                if (status != BangumiStatus.All)
                {
                    requestBuilder.AddQueryParam("type", (int)status);
                }
            }

            requestBuilder.AddQueryParam("limit", PageSize);
            requestBuilder.AddQueryParam("offset", offset);
            requestBuilder.Accept(HttpAccept.Json);

            var httpReq = new ImportListRequest(requestBuilder.Build());

            if (Settings.AccessToken.IsNotNullOrWhiteSpace())
            {
                httpReq.HttpRequest.Headers.Add("Authorization", $"Bearer {Settings.AccessToken}");
            }

            return httpReq;
        }
    }
}
