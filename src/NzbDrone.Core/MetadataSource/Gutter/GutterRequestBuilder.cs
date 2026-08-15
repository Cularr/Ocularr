using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public interface IGutterRequestBuilder
    {
        IHttpRequestBuilderFactory GutterApi { get; }
    }

    public class GutterRequestBuilder : IGutterRequestBuilder
    {
        public GutterRequestBuilder(IConfigFileProvider configFile)
        {
            GutterApi = new HttpRequestBuilder($"{configFile.GutterBaseUrl.TrimEnd('/')}/v1/{{route}}")
                .CreateFactory();
        }

        public IHttpRequestBuilderFactory GutterApi { get; }
    }
}
