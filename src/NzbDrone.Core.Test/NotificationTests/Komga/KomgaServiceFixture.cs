using System;
using System.Collections.Generic;
using System.Net;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Notifications.Komga;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests.Komga
{
    [TestFixture]
    public class KomgaServiceFixture : CoreTest<KomgaService>
    {
        private KomgaSettings _settings;
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _settings = new KomgaSettings
            {
                Host = "localhost",
                Port = 25600,
                ApiKey = "test-api-key",
                UpdateLibrary = true
            };

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Title = "Test Series")
                                     .Build();
        }

        [Test]
        public void should_scan_specific_library_when_library_id_set()
        {
            _settings.LibraryId = "lib-123";

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IKomgaProxy>()
                  .Verify(v => v.ScanLibrary(_settings, "lib-123"), Times.Once());
        }

        [Test]
        public void should_find_series_and_scan_its_library_when_no_library_id()
        {
            _settings.LibraryId = null;

            var komgaSeries = new KomgaSeriesResource
            {
                Id = "series-1",
                LibraryId = "lib-456",
                Name = "Test Series",
                BooksCount = 10
            };

            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.FindSeries(_settings, _series))
                  .Returns(komgaSeries);

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IKomgaProxy>()
                  .Verify(v => v.ScanLibrary(_settings, "lib-456"), Times.Once());
        }

        [Test]
        public void should_scan_all_libraries_when_series_not_found()
        {
            _settings.LibraryId = null;

            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.FindSeries(_settings, _series))
                  .Returns((KomgaSeriesResource)null);

            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Returns(
                  [
                      new KomgaLibraryResource { Id = "lib-1", Name = "Library 1", Root = "/comics", Unavailable = false },
                      new KomgaLibraryResource { Id = "lib-2", Name = "Library 2", Root = "/manga", Unavailable = false }
                  ]);

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IKomgaProxy>()
                  .Verify(v => v.ScanLibrary(_settings, It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_scan_all_libraries()
        {
            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Returns(
                  [
                      new KomgaLibraryResource { Id = "lib-1", Name = "Library 1", Root = "/comics", Unavailable = false },
                      new KomgaLibraryResource { Id = "lib-2", Name = "Library 2", Root = "/manga", Unavailable = false }
                  ]);

            Subject.ScanAllLibraries(_settings);

            Mocker.GetMock<IKomgaProxy>()
                  .Verify(v => v.ScanLibrary(_settings, "lib-1"), Times.Once());
            Mocker.GetMock<IKomgaProxy>()
                  .Verify(v => v.ScanLibrary(_settings, "lib-2"), Times.Once());
        }

        [Test]
        public void should_return_null_on_successful_test()
        {
            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Returns([]);

            var result = Subject.Test(_settings);

            result.Should().BeNull();
        }

        [Test]
        public void should_return_failure_on_authentication_error()
        {
            var request = new HttpRequest("http://localhost:25600/api/v1/libraries");
            var response = new HttpResponse(request, new HttpHeader(), "", HttpStatusCode.Unauthorized);

            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Throws(new HttpException(request, response));

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString("NotificationsValidationInvalidApiKey"))
                  .Returns("InvalidApiKey");

            var result = Subject.Test(_settings);

            result.Should().NotBeNull();
            result.PropertyName.Should().Be("ApiKey");
            result.ErrorMessage.Should().Be("InvalidApiKey");
        }

        [Test]
        public void should_return_failure_on_server_error()
        {
            var request = new HttpRequest("http://localhost:25600/api/v1/libraries");
            var response = new HttpResponse(request, new HttpHeader(), "", HttpStatusCode.InternalServerError);

            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Throws(new HttpException(request, response));

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", It.IsAny<Dictionary<string, object>>()))
                  .Returns("Unable to connect");

            var result = Subject.Test(_settings);

            result.Should().NotBeNull();
            result.PropertyName.Should().Be("Host");

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_return_failure_on_connection_timeout()
        {
            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Throws(new Exception("Connection timed out"));

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", It.IsAny<Dictionary<string, object>>()))
                  .Returns("Unable to connect");

            var result = Subject.Test(_settings);

            result.Should().NotBeNull();
            result.PropertyName.Should().Be("Host");

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_scan_when_library_list_is_empty()
        {
            _settings.LibraryId = null;

            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.FindSeries(_settings, _series))
                  .Returns((KomgaSeriesResource)null);

            Mocker.GetMock<IKomgaProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Returns([]);

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IKomgaProxy>()
                  .Verify(v => v.ScanLibrary(_settings, It.IsAny<string>()), Times.Never());
        }
    }
}
