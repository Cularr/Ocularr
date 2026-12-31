using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Comick;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.Comick
{
    [TestFixture]
    public class ComickImportFixture : CoreTest<ComickImport>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(new OcularrCloudRequestBuilder());

            Subject.Definition = new ImportListDefinition
            {
                Id = 3,
                Settings = new ComickSettings
                {
                    AccessToken = "access",
                    RefreshToken = "refresh",
                    Expires = DateTime.UtcNow.AddDays(1)
                }
            };

            Mocker.GetMock<IImportListItemService>()
                  .Setup(s => s.GetAllForLists(It.IsAny<List<int>>()))
                  .Returns(new List<ImportListItemInfo>());

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => Url(r).Contains("/integrations/v1/titles/"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"data\": { \"external_ids\": { \"anilist\": null, \"myanimelist\": null, \"mangabaka\": null, \"mangaupdates\": null } } }"));
        }

        private static string Url(HttpRequest request) => Uri.UnescapeDataString(request.Url.FullUri);

        private static string Entry(string hid, string rating = "null")
        {
            return $"{{ \"hid\": \"{hid}\", \"title\": \"Title {hid}\", \"slug\": \"{hid}\", \"media_type\": \"manga\", \"status\": 1, \"rating\": {rating} }}";
        }

        private void GivenLibrary(string cursor, string nextCursor, params string[] entries)
        {
            var next = nextCursor == null ? "null" : $"\"{nextCursor}\"";

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => Url(r).Contains("/me/library?") && (cursor == null ? !Url(r).Contains("cursor=") : Url(r).Contains($"cursor={cursor}")))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"data\": [{string.Join(",", entries)}], \"next_cursor\": {next} }}"));
        }

        private void GivenTitle(string hid, string externalIds)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => Url(r).EndsWith($"/integrations/v1/titles/{hid}"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"data\": {{ \"hid\": \"{hid}\", \"external_ids\": {externalIds} }} }}"));
        }

        [Test]
        public void should_start_oauth_through_system_service()
        {
            var callbackUrl = "http://localhost:8989/oauth.html";

            var result = Subject.RequestAction("startOAuth", new Dictionary<string, string> { { "callbackUrl", callbackUrl } });

            result.GetType().GetProperty("OauthUrl").GetValue(result).Should()
                  .Be($"https://system.ocularr.ink/v1/oauth/comick/authorize?state={Uri.EscapeDataString(callbackUrl)}");
        }

        [Test]
        public void should_renew_expiring_token_through_system_service()
        {
            ((ComickSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse<ImportListAuthToken>(new HttpResponse(r, new HttpHeader(), "{ \"access_token\": \"new\", \"expires_in\": 3600, \"refresh_token\": \"next\" }")));

            GivenLibrary(null, null);

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Post<ImportListAuthToken>(It.Is<HttpRequest>(r => r.Url.FullUri == "https://system.ocularr.ink/v1/oauth/comick/renew" && r.Headers.ContentType == "application/x-www-form-urlencoded" && r.ContentSummary == null && Encoding.UTF8.GetString(r.ContentData) == "refresh_token=refresh")), Times.Once());

            var settings = (ComickSettings)Subject.Definition.Settings;
            settings.AccessToken.Should().Be("new");
            settings.RefreshToken.Should().Be("next");
        }

        [Test]
        public void should_fail_fetch_when_token_renewal_fails()
        {
            ((ComickSettings)Subject.Definition.Settings).Expires = DateTime.UtcNow.AddMinutes(1);

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Post<ImportListAuthToken>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => throw new HttpException(new HttpResponse(r, new HttpHeader(), "{}", HttpStatusCode.InternalServerError)));

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => throw new HttpException(new HttpResponse(r, new HttpHeader(), "{}", HttpStatusCode.Unauthorized)));

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_add_tracker_ids_before_comick_link()
        {
            GivenLibrary(null, null, Entry("rXYgRqhf"));
            GivenTitle("rXYgRqhf", "{ \"anilist\": \"105778\", \"myanimelist\": \"116778\", \"mangabaka\": \"1677\", \"mangaupdates\": \"rlpe3ta\" }");

            var result = Subject.Fetch();

            var links = result.Series.Single().ExternalLinks;
            links.Select(l => l.Name).Should().Equal("MangaBaka", "AniList", "MyAnimeList", "MangaUpdates", "Comick");
            links.Select(l => l.ExternalId).Should().Equal("1677", "105778", "116778", "rlpe3ta", "rXYgRqhf");
        }

        [Test]
        public void should_skip_missing_tracker_ids()
        {
            GivenLibrary(null, null, Entry("rXYgRqhf"));
            GivenTitle("rXYgRqhf", "{ \"anilist\": \"105778\", \"myanimelist\": null, \"mangabaka\": \"\", \"mangaupdates\": null }");

            var result = Subject.Fetch();

            result.Series.Single().ExternalLinks.Select(l => l.Name).Should().Equal("AniList", "Comick");
        }

        [Test]
        public void should_not_look_up_titles_already_resolved_for_this_list()
        {
            Mocker.GetMock<IImportListItemService>()
                  .Setup(s => s.GetAllForLists(It.Is<List<int>>(l => l.Single() == 3)))
                  .Returns(new List<ImportListItemInfo>
                  {
                      new ImportListItemInfo
                      {
                          ForeignSeriesId = Guid.NewGuid(),
                          ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "Comick", ExternalId = "rXYgRqhf" } }
                      }
                  });

            GivenLibrary(null, null, Entry("rXYgRqhf"), Entry("ICqAPx8f"));

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => Url(r).EndsWith("/titles/rXYgRqhf"))), Times.Never());
            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => Url(r).EndsWith("/titles/ICqAPx8f"))), Times.Once());
        }

        [Test]
        public void should_keep_item_when_title_lookup_is_not_found()
        {
            GivenLibrary(null, null, Entry("rXYgRqhf"));

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => Url(r).EndsWith("/titles/rXYgRqhf"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{ \"error\": \"not_found\" }", HttpStatusCode.NotFound));

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeFalse();
            result.Series.Single().ExternalLinks.Select(l => l.Name).Should().Equal("Comick");
        }

        [Test]
        public void should_follow_cursor_when_rating_filter_empties_a_page()
        {
            ((ComickSettings)Subject.Definition.Settings).MinimumRating = 8;

            GivenLibrary(null, "c2", Enumerable.Range(1, 100).Select(i => Entry($"low{i}", "3")).ToArray());
            GivenLibrary("c2", null, Entry("good", "9"));

            var result = Subject.Fetch();

            result.Series.Select(s => s.ExternalLinks.Last().ExternalId).Should().Equal("good");
        }

        [Test]
        public void should_keep_one_item_per_comick_title()
        {
            GivenLibrary(null, null, Entry("rXYgRqhf"), Entry("rXYgRqhf"), Entry("ICqAPx8f"));

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(2);
        }
    }
}
