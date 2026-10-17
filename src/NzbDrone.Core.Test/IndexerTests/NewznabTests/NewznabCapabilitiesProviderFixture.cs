using System;
using System.Xml;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    [TestFixture]
    public class NewznabCapabilitiesProviderFixture : CoreTest<NewznabCapabilitiesProvider>
    {
        private NewznabSettings _settings;
        private string _caps;

        [SetUp]
        public void SetUp()
        {
            _settings = new NewznabSettings()
            {
                BaseUrl = "http://indxer.local"
            };

            _caps = ReadAllText("Files/Indexers/Newznab/newznab_caps.xml");
        }

        private void GivenCapsResponse(string caps)
        {
            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.Get(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), caps));
        }

        [Test]
        public void should_not_request_same_caps_twice()
        {
            GivenCapsResponse(_caps);

            Subject.GetCapabilities(_settings);
            Subject.GetCapabilities(_settings);

            Mocker.GetMock<IHttpClient>()
                .Verify(o => o.Get(It.IsAny<HttpRequest>()), Times.Once());
        }

        [Test]
        public void should_report_pagesize()
        {
            GivenCapsResponse(_caps);

            var caps = Subject.GetCapabilities(_settings);

            caps.DefaultPageSize.Should().Be(25);
            caps.MaxPageSize.Should().Be(60);
        }

        [Test]
        public void should_use_default_pagesize_if_missing()
        {
            GivenCapsResponse(_caps.Replace("<limits", "<abclimits"));

            var caps = Subject.GetCapabilities(_settings);

            caps.DefaultPageSize.Should().Be(100);
            caps.MaxPageSize.Should().Be(100);
        }

        [Test]
        public void should_throw_if_failed_to_get()
        {
            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.Get(It.IsAny<HttpRequest>()))
                .Throws<Exception>();

            Assert.Throws<Exception>(() => Subject.GetCapabilities(_settings));
        }

        [Test]
        public void should_throw_if_xml_invalid()
        {
            GivenCapsResponse(_caps.Replace("<limits", "<>"));

            Assert.Throws<XmlException>(() => Subject.GetCapabilities(_settings));
        }

        [Test]
        public void should_not_throw_on_xml_data_unexpected()
        {
            GivenCapsResponse(_caps.Replace("5030", "asdf"));

            var result = Subject.GetCapabilities(_settings);

            result.Should().NotBeNull();

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_use_default_searchengine_if_missing()
        {
            GivenCapsResponse(_caps);

            var caps = Subject.GetCapabilities(_settings);

            caps.TextSearchEngine.Should().Be("sphinx");
            caps.ComicTextSearchEngine.Should().Be("sphinx");
        }

        [Test]
        public void should_use_specified_searchengine()
        {
            GivenCapsResponse(_caps.Replace("<search ", "<search searchEngine=\"raw\" ")
                                   .Replace("<tv-search ", "<tv-search searchEngine=\"raw2\" "));

            var caps = Subject.GetCapabilities(_settings);

            caps.TextSearchEngine.Should().Be("raw");
            caps.ComicTextSearchEngine.Should().Be("raw2");
        }

        [Test]
        public void should_parse_comic_category_7030()
        {
            var capsWithComics = _caps.Replace(
                "<category id=\"7000\" name=\"Other\">",
                "<category id=\"7000\" name=\"Other\"><subcat id=\"7030\" name=\"Comics\"/>");

            GivenCapsResponse(capsWithComics);

            var caps = Subject.GetCapabilities(_settings);

            caps.Categories.Should().Contain(c => c.Id == 7000);
            var otherCategory = caps.Categories.Find(c => c.Id == 7000);
            otherCategory.Subcategories.Should().Contain(s => s.Id == 7030);
        }

        [Test]
        public void should_parse_comic_search_params_with_comicid()
        {
            var capsWithComicParams = _caps.Replace(
                "<tv-search available=\"yes\"/>",
                "<tv-search available=\"yes\" supportedParams=\"q,comicid,volume,ep\"/>");

            GivenCapsResponse(capsWithComicParams);

            var caps = Subject.GetCapabilities(_settings);

            caps.SupportedComicSearchParameters.Should().Contain("comicid");
            caps.SupportedComicSearchParameters.Should().Contain("volume");
            caps.SupportedComicSearchParameters.Should().Contain("ep");
        }

        [Test]
        public void should_parse_comic_search_params_with_mangaupdatesid()
        {
            var capsWithMangaUpdates = _caps.Replace(
                "<tv-search available=\"yes\"/>",
                "<tv-search available=\"yes\" supportedParams=\"q,mangaupdatesid,volume,ep\"/>");

            GivenCapsResponse(capsWithMangaUpdates);

            var caps = Subject.GetCapabilities(_settings);

            caps.SupportedComicSearchParameters.Should().Contain("mangaupdatesid");
        }

        [Test]
        public void should_include_apikey_in_url_when_provided()
        {
            _settings.ApiKey = "my-test-api-key";
            GivenCapsResponse(_caps);

            Subject.GetCapabilities(_settings);

            Mocker.GetMock<IHttpClient>()
                .Verify(o => o.Get(It.Is<HttpRequest>(r => r.Url.FullUri.Contains("apikey=my-test-api-key"))), Times.Once());
        }

        [Test]
        public void should_not_include_apikey_in_url_when_empty()
        {
            _settings.ApiKey = "";
            GivenCapsResponse(_caps);

            Subject.GetCapabilities(_settings);

            Mocker.GetMock<IHttpClient>()
                .Verify(o => o.Get(It.Is<HttpRequest>(r => !r.Url.FullUri.Contains("apikey="))), Times.Once());
        }

        [Test]
        public void should_parse_supported_params_from_search_element()
        {
            var capsWithParams = _caps.Replace(
                "<search available=\"yes\"/>",
                "<search available=\"yes\" supportedParams=\"q,author,title\"/>");

            GivenCapsResponse(capsWithParams);

            var caps = Subject.GetCapabilities(_settings);

            caps.SupportedSearchParameters.Should().Contain("q");
            caps.SupportedSearchParameters.Should().Contain("author");
            caps.SupportedSearchParameters.Should().Contain("title");
        }

        [Test]
        public void should_set_supported_search_parameters_to_null_when_search_unavailable()
        {
            var capsNoSearch = _caps.Replace(
                "<search available=\"yes\"/>",
                "<search available=\"no\"/>");

            GivenCapsResponse(capsNoSearch);

            var caps = Subject.GetCapabilities(_settings);

            caps.SupportedSearchParameters.Should().BeNull();
        }

        [Test]
        public void should_set_comic_search_parameters_to_null_when_tv_search_unavailable()
        {
            var capsNoTvSearch = _caps.Replace(
                "<tv-search available=\"yes\"/>",
                "<tv-search available=\"no\"/>");

            GivenCapsResponse(capsNoTvSearch);

            var caps = Subject.GetCapabilities(_settings);

            caps.SupportedComicSearchParameters.Should().BeNull();
        }

        [Test]
        public void should_enable_aggregate_id_search_when_tv_search_has_supported_params()
        {
            var capsWithParams = _caps.Replace(
                "<tv-search available=\"yes\"/>",
                "<tv-search available=\"yes\" supportedParams=\"q,foreignSeriesId,malid,volume,ep\"/>");

            GivenCapsResponse(capsWithParams);

            var caps = Subject.GetCapabilities(_settings);

            caps.SupportsAggregateIdSearch.Should().BeTrue();
        }

        [Test]
        public void should_not_enable_aggregate_id_search_when_tv_search_has_no_supported_params()
        {
            GivenCapsResponse(_caps);

            var caps = Subject.GetCapabilities(_settings);

            caps.SupportsAggregateIdSearch.Should().BeFalse();
        }

        [Test]
        public void should_parse_books_category_8000_with_comics_subcategory()
        {
            var capsWithBooks = _caps.Replace(
                "</categories>",
                "<category id=\"8000\" name=\"Books\"><subcat id=\"8020\" name=\"Comics\"/></category></categories>");

            GivenCapsResponse(capsWithBooks);

            var caps = Subject.GetCapabilities(_settings);

            caps.Categories.Should().Contain(c => c.Id == 8000);
            var booksCategory = caps.Categories.Find(c => c.Id == 8000);
            booksCategory.Subcategories.Should().Contain(s => s.Id == 8020);
        }

        [Test]
        public void should_parse_category_description()
        {
            var capsWithDescription = _caps.Replace(
                "<category id=\"5000\" name=\"TV\">",
                "<category id=\"5000\" name=\"TV\" description=\"Television Shows\">");

            GivenCapsResponse(capsWithDescription);

            var caps = Subject.GetCapabilities(_settings);

            var tvCategory = caps.Categories.Find(c => c.Id == 5000);
            tvCategory.Description.Should().Be("Television Shows");
        }
    }
}
