using NzbDrone.Common.Http;

namespace NzbDrone.Common.Cloud
{
    public interface IOcularrCloudRequestBuilder
    {
        IHttpRequestBuilderFactory Services { get; }
    }

    public class OcularrCloudRequestBuilder : IOcularrCloudRequestBuilder
    {
        public OcularrCloudRequestBuilder()
        {
            Services = new HttpRequestBuilder("https://system.ocularr.ink/v1/")
                .CreateFactory();
        }

        public IHttpRequestBuilderFactory Services { get; }
    }
}
