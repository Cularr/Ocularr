using System;
using System.Net;
using System.Text.Json.Serialization.Metadata;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterRateLimitFixture : CoreTest<GutterProxy>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/v1/{route}").CreateFactory());
        }

        private static HttpResponseAot<SeriesResource> Response(HttpRequest request, HttpStatusCode statusCode, string retryAfter = "1")
        {
            var headers = new HttpHeader();
            headers["Retry-After"] = retryAfter;

            return new HttpResponseAot<SeriesResource>(new HttpResponse(request, headers, "{}", statusCode), GutterJsonContext.Default.SeriesResource);
        }

        [Test]
        public void should_retry_when_rate_limited()
        {
            var calls = 0;

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, _) => Response(r, ++calls == 1 ? HttpStatusCode.TooManyRequests : HttpStatusCode.NotFound));

            Assert.Throws<SeriesNotFoundException>(() => Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English));

            Mocker.GetMock<IHttpClient>()
                  .Verify(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()), Times.Exactly(2));
        }

        [Test]
        public void should_give_up_after_repeated_rate_limits()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, _) => Response(r, HttpStatusCode.TooManyRequests));

            Assert.Throws<HttpException>(() => Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English));

            Mocker.GetMock<IHttpClient>()
                  .Verify(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()), Times.Exactly(4));
        }

        [Test]
        public void should_not_retry_before_requested_retry_after()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()))
                  .Returns<HttpRequest, JsonTypeInfo<SeriesResource>>((r, _) => Response(r, HttpStatusCode.TooManyRequests, "60"));

            Assert.Throws<HttpException>(() => Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English));

            Mocker.GetMock<IHttpClient>()
                  .Verify(s => s.Get(It.IsAny<HttpRequest>(), It.IsAny<JsonTypeInfo<SeriesResource>>()), Times.Once());
        }
    }
}
