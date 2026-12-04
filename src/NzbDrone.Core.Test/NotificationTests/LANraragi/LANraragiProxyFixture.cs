using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Notifications.LANraragi;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.LANraragi
{
    [TestFixture]
    public class LANraragiProxyFixture : CoreTest<LANraragiProxy>
    {
        private const string ArchiveId = "28697b96f0ac5858be2614ed10ca47742c9522fd";

        private LANraragiSettings _settings;
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            _settings = new LANraragiSettings { Host = "localhost", ApiKey = "test-api-key" };

            GivenResponse("{}");
        }

        private void GivenResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => _request = r)
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), json, statusCode));
        }

        private string Body => Encoding.UTF8.GetString(_request.ContentData);

        [Test]
        public void should_send_base64_api_key()
        {
            Subject.Test(_settings);

            _request.Url.ToString().Should().Be("http://localhost:3000/api/shinobu");
            _request.Method.Should().Be(System.Net.Http.HttpMethod.Get);
            _request.Headers.GetValues("Authorization").Should().Contain("Bearer dGVzdC1hcGkta2V5");
        }

        [Test]
        public void should_read_metadata()
        {
            GivenResponse("{\"arcid\":\"" + ArchiveId + "\",\"title\":\"Fate GO MEMO\",\"tags\":\"parody:fate grand order, group:wadamemo, date_added:1553537258\",\"summary\":null}");

            var metadata = Subject.GetMetadata(_settings, ArchiveId);

            _request.Url.ToString().Should().Be($"http://localhost:3000/api/archives/{ArchiveId}/metadata");
            metadata.Id.Should().Be(ArchiveId);
            metadata.Title.Should().Be("Fate GO MEMO");
            metadata.Tags.Should().Be("parody:fate grand order, group:wadamemo, date_added:1553537258");
        }

        [Test]
        public void should_return_null_for_unknown_archive()
        {
            GivenResponse("{\"operation\":\"metadata\",\"error\":\"This ID doesn't exist on the server.\",\"success\":0}", HttpStatusCode.BadRequest);

            Subject.GetMetadata(_settings, ArchiveId).Should().BeNull();
            _request.SuppressHttpErrorStatusCodes.Should().Contain(HttpStatusCode.BadRequest);
        }

        [Test]
        public void should_update_metadata_in_form_body()
        {
            Subject.UpdateMetadata(_settings, ArchiveId, "Sousou no Frieren Vol. 1", "series:Sousou no Frieren, date_added:1553537258", null);

            _request.Method.Should().Be(System.Net.Http.HttpMethod.Put);
            _request.Url.ToString().Should().Be($"http://localhost:3000/api/archives/{ArchiveId}/metadata");
            _request.Headers.ContentType.Should().Be("application/x-www-form-urlencoded");
            Body.Should().Be("tags=series%3ASousou%20no%20Frieren%2C%20date_added%3A1553537258&title=Sousou%20no%20Frieren%20Vol.%201");
        }

        [Test]
        public void should_send_long_summary_in_body_not_url()
        {
            var summary = string.Concat(Enumerable.Repeat("デンジは悪魔の力を持つ少年。", 70));

            Subject.UpdateMetadata(_settings, ArchiveId, null, "series:Chainsaw Man", summary);

            _request.Url.Query.Should().BeEmpty();
            _request.Headers.ContentType.Should().StartWith("multipart/form-data");
            Body.Should().Contain("name=\"summary\"").And.Contain(summary);
            Body.Should().NotContain("name=\"title\"");
        }

        [Test]
        public void should_create_tankoubon_with_form_name_and_tag()
        {
            var requests = new List<HttpRequest>();
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(requests.Add)
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{\"operation\":\"create_tankoubon\",\"tankoubon_id\":\"TANK_1688616437\",\"success\":1}"));

            Subject.CreateTankoubon(_settings, "Sousou no Frieren", "ocularr:3f8a2c1e-7b4d-4e9a-9c2f-1d5e6a7b8c9d").Should().Be("TANK_1688616437");

            requests.Should().HaveCount(2);
            requests[0].Method.Should().Be(System.Net.Http.HttpMethod.Put);
            requests[0].Url.ToString().Should().Be("http://localhost:3000/api/tankoubons");
            requests[0].Headers.ContentType.Should().Be("application/x-www-form-urlencoded");
            Encoding.UTF8.GetString(requests[0].ContentData).Should().Be("name=Sousou%20no%20Frieren");
            requests[1].Method.Should().Be(System.Net.Http.HttpMethod.Put);
            requests[1].Url.ToString().Should().Be("http://localhost:3000/api/tankoubons/TANK_1688616437");
            var body = Newtonsoft.Json.Linq.JObject.Parse(Encoding.UTF8.GetString(requests[1].ContentData));
            body["metadata"]["tags"].ToString().Should().Be("ocularr:3f8a2c1e-7b4d-4e9a-9c2f-1d5e6a7b8c9d");
            body["archives"].Should().BeNull();
        }

        [Test]
        public void should_read_all_tankoubons()
        {
            GivenResponse("{\"filtered\":2,\"result\":[{\"archives\":[],\"id\":\"TANK_1688616437\",\"name\":\"Favourites\",\"summary\":\"\",\"tags\":\"\"},{\"archives\":[\"" + ArchiveId + "\"],\"id\":\"TANK_1688616500\",\"name\":\"Sousou no Frieren\",\"summary\":\"\",\"tags\":\"ocularr:3f8a2c1e-7b4d-4e9a-9c2f-1d5e6a7b8c9d\"}],\"total\":2}");

            var tankoubons = Subject.GetTankoubons(_settings);

            _request.Url.ToString().Should().Be("http://localhost:3000/api/tankoubons?page=-1");
            tankoubons.Should().HaveCount(2);
            tankoubons[1].Id.Should().Be("TANK_1688616500");
            tankoubons[1].Name.Should().Be("Sousou no Frieren");
            tankoubons[1].Tags.Should().Be("ocularr:3f8a2c1e-7b4d-4e9a-9c2f-1d5e6a7b8c9d");
        }

        [Test]
        public void should_replace_tankoubon_archives_with_json()
        {
            Subject.UpdateTankoubonArchives(_settings, "TANK_1688616437", new List<string> { ArchiveId });

            _request.Method.Should().Be(System.Net.Http.HttpMethod.Put);
            _request.Url.ToString().Should().Be("http://localhost:3000/api/tankoubons/TANK_1688616437");
            Newtonsoft.Json.Linq.JObject.Parse(Body)["archives"].ToObject<List<string>>().Should().Equal(ArchiveId);
        }

        [Test]
        public void should_post_clean_and_rescan()
        {
            Subject.CleanDatabase(_settings);
            _request.Method.Should().Be(System.Net.Http.HttpMethod.Post);
            _request.Url.ToString().Should().Be("http://localhost:3000/api/database/clean");

            Subject.Rescan(_settings);
            _request.Method.Should().Be(System.Net.Http.HttpMethod.Post);
            _request.Url.ToString().Should().Be("http://localhost:3000/api/shinobu/rescan");
        }
    }
}
