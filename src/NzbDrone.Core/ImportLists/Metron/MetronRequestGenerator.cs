using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists.Metron
{
    public class MetronRequestGenerator : IImportListRequestGenerator
    {
        public const int PageSize = 100;
        public const int MaxPages = 200;

        public MetronSettings Settings { get; set; }

        public virtual ImportListPageableRequestChain GetListItems()
        {
            var pageableReq = new ImportListPageableRequestChain();

            if ((MetronListType)Settings.ListType != MetronListType.WeeklyReleases)
            {
                pageableReq.Add(GetSeriesRequests(null));

                return pageableReq;
            }

            var publishers = (Settings.Publishers ?? []).Select(p => p.Trim()).Where(p => p.IsNotNullOrWhiteSpace()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            foreach (var publisher in publishers.DefaultIfEmpty(null))
            {
                pageableReq.Add(GetSeriesRequests(publisher));
            }

            return pageableReq;
        }

        private IEnumerable<ImportListRequest> GetSeriesRequests(string publisher)
        {
            for (var page = 1; page <= MaxPages; page++)
            {
                yield return GetSeriesRequest(page, publisher);
            }
        }

        private ImportListRequest GetSeriesRequest(int page, string publisher)
        {
            var listType = (MetronListType)Settings.ListType;
            var resource = listType switch
            {
                MetronListType.Collection => "collection/",
                MetronListType.WeeklyReleases => "issue/",
                _ => "pull_list/series/"
            };

            var builder = new HttpRequestBuilder(Settings.BaseUrl.Trim().TrimEnd('/'))
                .Resource(resource);

            if (listType == MetronListType.WeeklyReleases)
            {
                var today = DateTime.UtcNow.Date;
                var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

                builder.AddQueryParam("store_date_range_after", monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                       .AddQueryParam("store_date_range_before", monday.AddDays(6).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

                if (publisher != null)
                {
                    builder.AddQueryParam("publisher_name", publisher);
                }
            }

            var request = builder
                .AddQueryParam("page", page)
                .SetHeader("Authorization", $"Bearer {Settings.ApiToken.Trim()}")
                .Accept(HttpAccept.Json)
                .Build();

            return new ImportListRequest(request);
        }
    }
}
