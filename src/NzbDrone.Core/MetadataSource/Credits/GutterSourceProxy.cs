using System.Collections.Generic;
using System.Text.RegularExpressions;
using NzbDrone.Common.Http;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;

namespace NzbDrone.Core.MetadataSource.Credits
{
    public interface IGutterSourceProxy
    {
        List<SourceResource> GetSources();
        SourceIcon GetIcon(string icon);
    }

    public record SourceIcon(byte[] Data, string Extension);

    public class GutterSourceProxy : IGutterSourceProxy
    {
        private const int MaxIconSize = 256 * 1024;

        private static readonly Regex IconPathRegex = new(@"\A/v1/(sources/[A-Za-z0-9_-]{1,50}/icon)\z", RegexOptions.Compiled);

        private static readonly Dictionary<string, string> IconExtensions = new()
        {
            { "image/svg+xml", ".svg" },
            { "image/png", ".png" },
            { "image/jpeg", ".jpg" },
            { "image/webp", ".webp" }
        };

        private readonly IHttpClient _httpClient;
        private readonly IHttpRequestBuilderFactory _requestBuilder;

        public GutterSourceProxy(IHttpClient httpClient, IGutterRequestBuilder requestBuilder)
        {
            _httpClient = httpClient;
            _requestBuilder = requestBuilder.GutterApi;
        }

        public List<SourceResource> GetSources()
        {
            var request = _requestBuilder.Create()
                                         .SetSegment("route", "sources")
                                         .Build();

            return _httpClient.Get(request, GutterJsonContext.Default.ListSourceResource).Resource ?? new List<SourceResource>();
        }

        public SourceIcon GetIcon(string icon)
        {
            var match = IconPathRegex.Match(icon ?? string.Empty);

            if (!match.Success)
            {
                return null;
            }

            var request = _requestBuilder.Create()
                                         .SetSegment("route", match.Groups[1].Value)
                                         .Build();

            request.SuppressHttpError = true;

            var response = _httpClient.Get(request);
            var contentType = response.Headers.ContentType?.Split(';')[0].Trim().ToLowerInvariant();

            if (response.HasHttpError ||
                response.ResponseData == null ||
                response.ResponseData.Length == 0 ||
                response.ResponseData.Length > MaxIconSize ||
                contentType == null ||
                !IconExtensions.TryGetValue(contentType, out var extension))
            {
                return null;
            }

            return new SourceIcon(response.ResponseData, extension);
        }
    }
}
