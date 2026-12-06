using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications.Emby;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.MediaBrowser
{
    [TestFixture]
    public class MediaBrowserProxyFixture : CoreTest<MediaBrowserProxy>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title", Year = 2012 };

            var json = @"{ ""Items"": [
                { ""Name"": ""Series Title"", ""Path"": ""/comics/Series Title (Other)"", ""ProviderIds"": { ""BakaId"": 1 } },
                { ""Name"": ""Series Title"", ""Path"": ""/comics/Series Title"", ""ProviderIds"": { ""BakaId"": 7 } },
                { ""Name"": ""Series Title Deluxe"", ""Path"": ""/comics/Series Title Deluxe"", ""ProviderIds"": { ""AniList"": ""3"" } }
            ] }";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<MediaBrowserItems>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<MediaBrowserItems>(new HttpResponse(r, new HttpHeader(), json)));

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink> { new ExternalLink { SeriesId = 1, Name = "MangaBaka", ExternalId = "7" } });
        }

        [Test]
        public void should_match_series_by_mangabaka_id()
        {
            Subject.GetPaths(new MediaBrowserSettings { Host = "localhost", ApiKey = "key" }, _series).Should().BeEquivalentTo(new[] { "/comics/Series Title" });
        }

        [Test]
        public void should_load_external_ids_once_for_all_items()
        {
            Subject.GetPaths(new MediaBrowserSettings { Host = "localhost", ApiKey = "key" }, _series);

            Mocker.GetMock<ISeriesExternalLinkService>().Verify(v => v.GetBySeriesId(1), Times.Once());
            Mocker.GetMock<ISeriesExternalLinkService>().Verify(v => v.FindBySeriesIdAndName(It.IsAny<int>(), It.IsAny<string>()), Times.Never());
        }
    }
}
