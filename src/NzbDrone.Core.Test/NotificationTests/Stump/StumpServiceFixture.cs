using System.Collections.Generic;
using System.Net;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Notifications.Stump;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests.Stump
{
    [TestFixture]
    public class StumpServiceFixture : CoreTest<StumpService>
    {
        private StumpSettings _settings;
        private Series _series;
        private List<StumpLibraryResource> _libraries;

        [SetUp]
        public void Setup()
        {
            _settings = new StumpSettings
            {
                Host = "localhost",
                ApiKey = "test-api-key"
            };

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = "/data/Manga/Series Title")
                                     .With(s => s.VolumeFolder = false)
                                     .Build();

            _libraries = new List<StumpLibraryResource>
            {
                GivenLibrary("lib1", "/data", "COLLECTION_BASED"),
                GivenLibrary("lib2", "/data/Manga", "SERIES_BASED")
            };

            Mocker.GetMock<IStumpProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Returns(_libraries);
        }

        private static StumpLibraryResource GivenLibrary(string id, string path, string pattern)
        {
            return new StumpLibraryResource { Id = id, Path = path, Config = new StumpLibraryConfigResource { LibraryPattern = pattern } };
        }

        [Test]
        public void should_scan_series_found_by_path()
        {
            Mocker.GetMock<IStumpProxy>()
                  .Setup(s => s.FindSeriesId(_settings, "/data/Manga/Series Title"))
                  .Returns("series1");

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanSeries(_settings, "series1"), Times.Once());
            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanLibrary(_settings, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_scan_library_for_series_with_volume_folders()
        {
            _series.VolumeFolder = true;

            Mocker.GetMock<IStumpProxy>()
                  .Setup(s => s.FindSeriesId(_settings, "/data/Manga/Series Title"))
                  .Returns("series1");

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanLibrary(_settings, "lib2"), Times.Once());
            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanSeries(_settings, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_scan_library_for_series_with_edition_folders()
        {
            _series.EditionFolder = true;

            Mocker.GetMock<IStumpProxy>()
                  .Setup(s => s.FindSeriesId(_settings, "/data/Manga/Series Title"))
                  .Returns("series1");

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanLibrary(_settings, "lib2"), Times.Once());
            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanSeries(_settings, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_map_series_path()
        {
            _settings.MapFrom = "/data/Manga";
            _settings.MapTo = "/manga";

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IStumpProxy>().Verify(v => v.FindSeriesId(_settings, "/manga/Series Title"), Times.Once());
        }

        [Test]
        public void should_scan_closest_library_when_series_is_new()
        {
            Subject.Scan(_settings, _series);

            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanLibrary(_settings, "lib2"), Times.Once());
            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanAllLibraries(_settings), Times.Never());
        }

        [Test]
        public void should_not_match_library_by_partial_folder_name()
        {
            _libraries.Clear();
            _libraries.Add(GivenLibrary("lib3", "/data/Manga/War", "SERIES_BASED"));

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanLibrary(_settings, It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanAllLibraries(_settings), Times.Once());
        }

        [Test]
        public void should_scan_all_libraries_when_no_library_holds_series()
        {
            _libraries.Clear();

            Subject.Scan(_settings, _series);

            Mocker.GetMock<IStumpProxy>().Verify(v => v.ScanAllLibraries(_settings), Times.Once());
        }

        [Test]
        public void should_return_series_in_series_based_libraries()
        {
            var other = Builder<Series>.CreateNew().With(s => s.Path = "/data/Comics/Series Title").Build();

            Subject.GetSeriesInSeriesBasedLibraries(_settings, new List<Series> { _series, other }).Should().BeEquivalentTo(new[] { _series });
        }

        [Test]
        public void should_return_no_series_when_stump_is_unreachable()
        {
            Mocker.GetMock<IStumpProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Throws(new WebException("refused"));

            Subject.GetSeriesInSeriesBasedLibraries(_settings, new List<Series> { _series }).Should().BeEmpty();
        }

        [Test]
        public void should_return_api_key_failure_when_unauthorized()
        {
            Mocker.GetMock<IStumpProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Throws(new HttpException(new HttpResponse(new HttpRequest("http://localhost:10801/api/graphql"), new HttpHeader(), "", HttpStatusCode.Unauthorized)));

            Subject.Test(_settings).PropertyName.Should().Be("ApiKey");
        }

        [Test]
        public void should_return_host_failure_when_unreachable()
        {
            Mocker.GetMock<IStumpProxy>()
                  .Setup(s => s.GetLibraries(_settings))
                  .Throws(new WebException("refused"));

            Subject.Test(_settings).PropertyName.Should().Be("Host");
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_pass_test_when_libraries_load()
        {
            Subject.Test(_settings).Should().BeNull();
        }
    }
}
