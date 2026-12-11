using System.Net;
using System.Text.Json.Serialization.Metadata;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    public abstract class GutterSeriesInfoTestBase : CoreTest<GutterProxy>
    {
        [SetUp]
        public void SetupGutterApi()
        {
            Mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/v1/{route}").CreateFactory());
        }

        protected void GivenResponse(HttpStatusCode statusCode, string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, _) => new HttpResponseAot<SeriesResource>(new HttpResponse(r, new HttpHeader(), json, statusCode), GutterJsonContext.Default.SeriesResource));
        }
    }
}
