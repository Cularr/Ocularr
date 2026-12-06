using System.Net;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Notifications.Kavita;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.Kavita
{
    [TestFixture]
    public class KavitaServiceFixture : CoreTest<KavitaService>
    {
        private KavitaSettings _settings;
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _settings = new KavitaSettings
            {
                Host = "localhost",
                ApiKey = "test-api-key"
            };

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = "/data/manga/Series Title")
                                     .Build();

            Mocker.GetMock<IKavitaProxy>()
                  .Setup(s => s.Authenticate(_settings))
                  .Returns(new KavitaUserResource { Token = "jwt" });
        }

        [Test]
        public void should_scan_series_folder()
        {
            Subject.Scan(_settings, _series);

            Mocker.GetMock<IKavitaProxy>()
                  .Verify(v => v.ScanFolder(_settings, "/data/manga/Series Title"), Times.Once());
        }

        [Test]
        public void should_map_series_folder()
        {
            _settings.MapFrom = "/data/manga";
            _settings.MapTo = "/manga";

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IKavitaProxy>()
                  .Verify(v => v.ScanFolder(_settings, "/manga/Series Title"), Times.Once());
        }

        [Test]
        public void should_scan_all_libraries_with_token()
        {
            Subject.ScanAllLibraries(_settings);

            Mocker.GetMock<IKavitaProxy>()
                  .Verify(v => v.ScanAllLibraries(_settings, "jwt"), Times.Once());
        }

        [Test]
        public void should_return_null_on_successful_test()
        {
            Subject.Test(_settings).Should().BeNull();

            Mocker.GetMock<IKavitaProxy>()
                  .Verify(v => v.GetLibraries(_settings, "jwt"), Times.Once());
        }

        [Test]
        public void should_return_invalid_api_key_on_unauthorized()
        {
            GivenAuthenticateFails(HttpStatusCode.Unauthorized);

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString("NotificationsValidationInvalidApiKey"))
                  .Returns("InvalidApiKey");

            var result = Subject.Test(_settings);

            result.PropertyName.Should().Be("ApiKey");
            result.ErrorMessage.Should().Be("InvalidApiKey");
        }

        [Test]
        public void should_require_admin_api_key()
        {
            var request = new HttpRequest("http://localhost:5000/api/Library/list");

            Mocker.GetMock<IKavitaProxy>()
                  .Setup(s => s.GetLibraries(_settings, "jwt"))
                  .Throws(new HttpException(request, new HttpResponse(request, new HttpHeader(), "", HttpStatusCode.Forbidden)));

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString("NotificationsKavitaValidationAdminRequired"))
                  .Returns("AdminRequired");

            var result = Subject.Test(_settings);

            result.PropertyName.Should().Be("ApiKey");
            result.ErrorMessage.Should().Be("AdminRequired");
        }

        private void GivenAuthenticateFails(HttpStatusCode statusCode)
        {
            var request = new HttpRequest("http://localhost:5000/api/Plugin/authenticate");

            Mocker.GetMock<IKavitaProxy>()
                  .Setup(s => s.Authenticate(_settings))
                  .Throws(new HttpException(request, new HttpResponse(request, new HttpHeader(), "", statusCode)));
        }
    }
}
