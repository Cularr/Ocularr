using NzbDrone.Common.Http;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Test.Common;
using NzbDrone.Test.Common.AutoMoq;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    public static class GutterMapperMockerExtensions
    {
        public static void GivenGutterMappers(this AutoMoqer mocker)
        {
            mocker.Resolve<IGutterTitleMapper, GutterTitleMapper>();
            mocker.Resolve<IGutterWorkMapper, GutterWorkMapper>();
            mocker.Resolve<IGutterSeriesMapper, GutterSeriesMapper>();
        }

        public static void GivenGutterTestApi(this AutoMoqer mocker)
        {
            mocker.GivenGutterMappers();

            mocker.GetMock<IGutterRequestBuilder>()
                  .Setup(s => s.GutterApi)
                  .Returns(new HttpRequestBuilder("http://gutter.test/v1/{route}").CreateFactory());
        }
    }
}
