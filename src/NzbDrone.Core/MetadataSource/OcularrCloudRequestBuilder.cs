using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.MetadataSource
{
    public interface IOcularrCloudRequestBuilder
    {
        IHttpRequestBuilderFactory GutterApi { get; }
        IHttpRequestBuilderFactory SystemApi { get; }
    }

    public class OcularrCloudRequestBuilder : IOcularrCloudRequestBuilder
    {
        public OcularrCloudRequestBuilder(IConfigFileProvider configFile)
        {
            var baseUrl = configFile.GutterBaseUrl;

            GutterApi = new HttpRequestBuilder($"{baseUrl.TrimEnd('/')}/v1/{{route}}")
                .CreateFactory();

            SystemApi = new HttpRequestBuilder("https://system.ocularr.ink/v1/")
                .CreateFactory();
        }

        public IHttpRequestBuilderFactory GutterApi { get; }
        public IHttpRequestBuilderFactory SystemApi { get; }
    }
}
