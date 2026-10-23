using System.Collections.Generic;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public class HardcoverRequestGenerator : IImportListRequestGenerator
    {
        public const int PageSize = 100;
        public const int MaxPages = 1000;
        public const int GraphicNovelCategory = 4;

        private const string Query = @"query ($where: user_books_bool_exp!, $limit: Int!, $offset: Int!) {
  me {
    user_books(where: $where, limit: $limit, offset: $offset, order_by: {id: asc}) {
      book {
        id
        title
        slug
        release_year
        book_series {
          featured
          series {
            id
            name
            slug
            identifiers
          }
        }
      }
    }
  }
}";

        public HardcoverSettings Settings { get; set; }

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
            var where = new Dictionary<string, object>();

            if ((HardcoverStatus)Settings.ListStatus != HardcoverStatus.All)
            {
                where["status_id"] = new Dictionary<string, object> { { "_eq", Settings.ListStatus } };
            }

            if (Settings.GraphicNovelsOnly)
            {
                where["book"] = new Dictionary<string, object> { { "book_category_id", new Dictionary<string, object> { { "_eq", GraphicNovelCategory } } } };
            }

            var request = new HttpRequestBuilder(Settings.BaseUrl.Trim().TrimEnd('/'))
                .Resource("v1/graphql")
                .Post()
                .Accept(HttpAccept.Json)
                .SetHeader("Authorization", $"Bearer {Settings.AccessToken}")
                .Build();

            request.Headers.ContentType = "application/json";
            request.SetContent(Json.ToJson(new
            {
                query = Query,
                variables = new { where, limit = PageSize, offset }
            }));

            return new ImportListRequest(request);
        }
    }
}
