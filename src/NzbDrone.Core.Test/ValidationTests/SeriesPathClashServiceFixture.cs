using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ValidationTests
{
    [TestFixture]
    public class SeriesPathClashServiceFixture : CoreTest<SeriesPathClashService>
    {
        private string _seriesPath;
        private List<Series> _series;

        [SetUp]
        public void Setup()
        {
            _seriesPath = Path.Combine(@"C:\Comics".AsOsAgnostic(), "Series Title");

            _series = new List<Series>
            {
                new Series { Id = 1, Title = "Series Title", Path = Path.Combine(@"C:\Old".AsOsAgnostic(), "Series Title (1940)") },
                new Series { Id = 2, Title = "Series Title", Path = Path.Combine(@"C:\Old".AsOsAgnostic(), "Series Title (2016)") }
            };

            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.AllSeriesPaths())
                  .Returns(new Dictionary<int, string> { { 1, _series[0].Path }, { 2, _series[1].Path } });
        }

        [Test]
        public void should_refuse_two_series_with_the_same_new_path()
        {
            var failure = Subject.FindClash(_series, new Dictionary<int, string> { { 1, _seriesPath }, { 2, _seriesPath } }, new HashSet<int>());

            failure.ErrorMessage.Should().Be($"Path '{_seriesPath}' is already configured for another series");
        }

        [Test]
        public void should_refuse_new_path_of_saved_series()
        {
            var failure = Subject.FindClash(new List<Series> { _series[1] }, new Dictionary<int, string> { { 2, _series[0].Path } }, new HashSet<int>());

            failure.Should().NotBeNull();
        }

        [Test]
        public void should_refuse_path_reserved_by_pending_move()
        {
            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Series> { new Series { Id = 1, Path = _series[0].Path, PendingPath = _seriesPath } });

            var failure = Subject.FindClash(new List<Series> { _series[1] }, new Dictionary<int, string> { { 2, _seriesPath } }, new HashSet<int> { 1 });

            failure.Should().NotBeNull();
        }

        [Test]
        public void should_accept_free_path()
        {
            Subject.FindClash(new List<Series> { _series[1] }, new Dictionary<int, string> { { 2, _seriesPath } }, new HashSet<int>()).Should().BeNull();
        }

        [Test]
        public void should_refuse_series_with_path_already_in_batch()
        {
            var series = new Series { Id = 0, Path = _seriesPath };
            var batch = new List<Series> { new Series { Id = 0, Path = _seriesPath } };

            Subject.FindClash(series, batch).ErrorMessage.Should().Be($"Path '{_seriesPath}' is already configured for another series");
        }

        [Test]
        public void should_accept_series_with_path_not_in_batch()
        {
            Subject.FindClash(new Series { Path = _seriesPath }, new List<Series> { new Series { Path = _series[0].Path } }).Should().BeNull();
        }
    }
}
