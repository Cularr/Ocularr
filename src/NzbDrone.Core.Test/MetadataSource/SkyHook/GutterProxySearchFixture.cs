using System;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;
using NzbDrone.Test.Common.Categories;

namespace NzbDrone.Core.Test.MetadataSource.SkyHook
{
    [TestFixture]
    [IntegrationTest]
    public class GutterProxySearchFixture : CoreTest<GutterProxy>
    {
        [SetUp]
        public void Setup()
        {
            UseRealHttp();
        }

        [TestCase("On the Way to Meet Mom", "On the Way to Meet Mom")]
        [TestCase("FULL METAL ALCHEMIST", "FULL METAL ALCHEMIST")]
        [TestCase("Slam Dunk", "Slam Dunk")]
        [TestCase("Yotsuba&!", "Yotsuba&!")]
        [TestCase("よつばと！", "Yotsuba&!")]
        [TestCase("薬屋のひとりごと", "The Apothecary Diaries")]
        [TestCase("Die Tagebücher der Apothekerin", "The Apothecary Diaries")]
        [TestCase("Spice & Wolf", "Spice & Wolf")]
        [TestCase("狼と香辛料", "Spice & Wolf")]
        [TestCase("V for Vendetta", "V for Vendetta")]
        [TestCase("Batman: Justice Buster", "Batman: Justice Buster")]

        [TestCase("baka:46063", "Joker: One Operation Joker")]
        [TestCase("baka:4088", "One Punch Man")]
        [TestCase("baka:677", "HUNTER×HUNTER")]
        [TestCase("bakaid:4088", "One Punch Man")]
        [TestCase("bakaid: 4088 ", "One Punch Man")]
        [TestCase("baka:725", "ONE-PUNCH MAN")]
        [TestCase("bakaid:725", "ONE-PUNCH MAN")]
        [TestCase("bakaid: 725 ", "ONE-PUNCH MAN")]
        public void successful_search(string title, string expected)
        {
            var result = Subject.SearchForNewSeries(title, Language.English);

            result.Should().NotBeEmpty();

            result[0].Title.Should().Be(expected);

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("mal", "23390", "ATTACK ON TITAN")]
        [TestCase("anilist", "53390", "ATTACK ON TITAN")]
        public void should_search_by_source(string source, string id, string expected)
        {
            var result = Subject.SearchForNewSeriesByExternalId(source, id, Language.English);

            result.Should().NotBeEmpty();

            result[0].Title.Should().Be(expected);

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("https://mangabaka.org/677", "HUNTER×HUNTER")]
        [TestCase("https://www.mangaupdates.com/series/mpt5n3o/hunter-x-hunter", "HUNTER×HUNTER")]
        [TestCase("https://kitsu.app/manga/68", "HUNTER×HUNTER")]
        public void should_search_by_url(string url, string expected)
        {
            var result = Subject.SearchForNewSeriesByExternalLink(new Uri(url), Language.English);

            result.Should().NotBeEmpty();

            result[0].Title.Should().Be(expected);

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("mangabaka/677")]
        [TestCase(null)]
        public void should_not_search_by_url_if_invalid(string url)
        {
            var httpClient = new Mock<IHttpClient>(MockBehavior.Strict);
            Mocker.SetConstant<IHttpClient>(httpClient.Object);
            var uri = url == null ? null : new Uri(url, UriKind.Relative);

            var result = Subject.SearchForNewSeriesByExternalLink(uri, Language.English);

            result.Should().BeEmpty();
            httpClient.VerifyNoOtherCalls();
        }

        [TestCase("bakaid:")]
        [TestCase("bakaid: 99999999999999999999")]
        [TestCase("bakaid: 0")]
        [TestCase("bakaid: -12")]
        [TestCase("bakaid:999999999")]
        [TestCase("gutterid:")]
        [TestCase("gutterid: 99999999999999999999")]
        [TestCase("gutterid: 0")]
        [TestCase("gutterid: -12")]
        [TestCase("gutterid:00000000-0000-0000-0000-000999999999")]
        [TestCase("adjalkwdjkalwdjklawjdlKAJD")]
        public void no_search_result(string term)
        {
            var result = Subject.SearchForNewSeries(term, Language.English);
            result.Should().BeEmpty();

            ExceptionVerification.IgnoreWarns();
        }

        [TestCase("gutterid:00000000-0000-0000-0000-000000000725")]
        [TestCase("ONE PUNCH MAN")]
        public void should_return_existing_series_if_found(string term)
        {
            var foreignSeriesId = new Guid("00000000-0000-0000-0000-000000000725");
            var existingSeries = new Series
            {
                ForeignSeriesId = foreignSeriesId
            };

            Mocker.GetMock<ISeriesService>().Setup(c => c.FindByForeignSeriesId(foreignSeriesId)).Returns(existingSeries);

            var result = Subject.SearchForNewSeries("gutterid: " + foreignSeriesId, Language.English);

            result.Should().Contain(existingSeries);
            result.Should().ContainSingle(c => c.ForeignSeriesId == foreignSeriesId);
        }
    }
}
