using System;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.ImportLists
{
    public static class ImportListRenewRequest
    {
        public static HttpRequest BuildRenewRequest(this HttpRequestBuilder builder, string resource, string refreshToken)
        {
            var request = builder.Resource(resource).Post().Build();

            request.Headers.ContentType = "application/x-www-form-urlencoded";
            request.SetContent($"refresh_token={Uri.EscapeDataString(refreshToken)}");

            return request;
        }
    }
}
