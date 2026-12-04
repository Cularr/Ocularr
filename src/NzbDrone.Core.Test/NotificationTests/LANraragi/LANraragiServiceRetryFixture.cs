using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications.LANraragi;

namespace NzbDrone.Core.Test.NotificationTests.LANraragi
{
    [TestFixture]
    public class LANraragiServiceRetryFixture : LANraragiServiceFixtureBase
    {
        [Test]
        public void should_wait_for_lanraragi_to_add_new_archives()
        {
            var id = GivenFile(1, known: false);
            Mocker.GetMock<ILANraragiProxy>()
                  .SetupSequence(s => s.GetMetadata(_settings, id))
                  .Returns((LANraragiMetadataResource)null)
                  .Returns(new LANraragiMetadataResource { Id = id, Title = "v01", Tags = string.Empty });

            Subject.Sync(_settings, _series);

            _sleeps.Should().Be(1);
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateMetadata(_settings, id, "Sousou no Frieren Vol. 1", "series:Sousou no Frieren, group:Kanehito Yamada", null), Times.Once());
        }

        [Test]
        public void should_retry_without_touching_tankoubon_while_archives_are_missing()
        {
            var known = GivenFile(1);
            GivenFile(2, known: false);
            GivenSeriesTankoubon();

            Subject.Sync(_settings, _series).Should().BeTrue();

            _sleeps.Should().BeGreaterThan(0);
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateMetadata(_settings, known, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once());
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_group_known_archives_on_last_attempt()
        {
            var known = GivenFile(1);
            GivenFile(2, known: false);
            GivenSeriesTankoubon();

            var retries = Enumerable.Range(0, 10).Select(_ => Subject.Sync(_settings, _series)).ToList();

            retries.Should().Equal(true, true, true, true, true, true, true, true, true, false);
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, "TANK_1688616500", new List<string> { known }), Times.Once());
        }

        [Test]
        public void should_count_attempts_again_after_finished_sync()
        {
            GivenFile(1);
            var late = GivenFile(2, known: false);
            Enumerable.Range(0, 9).ToList().ForEach(_ => Subject.Sync(_settings, _series));

            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetMetadata(_settings, late))
                  .Returns(new LANraragiMetadataResource { Id = late, Title = string.Empty, Tags = string.Empty });
            Subject.Sync(_settings, _series).Should().BeFalse();

            Mocker.GetMock<ILANraragiProxy>().Setup(s => s.GetMetadata(_settings, late)).Returns((LANraragiMetadataResource)null);
            Subject.Sync(_settings, _series).Should().BeTrue();
        }

        [Test]
        public void should_finish_when_every_archive_is_known()
        {
            GivenFile(1);

            Subject.Sync(_settings, _series).Should().BeFalse();
        }

        [Test]
        public void should_keep_waiting_while_lanraragi_adds_archives()
        {
            var first = GivenFile(1, known: false);
            var second = GivenFile(2, known: false);
            GivenKnownAfter(first, 3);
            GivenKnownAfter(second, 8);

            Subject.Sync(_settings, _series);

            _sleeps.Should().Be(8);
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, "TANK_1688616437", new List<string> { first, second }), Times.Once());
        }

        [Test]
        public void should_retry_while_a_file_is_unreachable_without_touching_tankoubon()
        {
            GivenFile(1);
            _files.Add(new WorkFile { Id = 2, SeriesId = _series.Id, Path = System.IO.Path.Combine(TempFolder, "unmounted", "Sousou no Frieren v02.cbz") });
            GivenSeriesTankoubon();

            var retries = Enumerable.Range(0, 10).Select(_ => Subject.Sync(_settings, _series)).ToList();

            retries.Should().Equal(true, true, true, true, true, true, true, true, true, false);
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_retry_after_lanraragi_errors()
        {
            var id = GivenFile(1);
            var request = new NzbDrone.Common.Http.HttpRequest("http://localhost:3000/api/archives/" + id + "/metadata");
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetMetadata(_settings, id))
                  .Throws(new NzbDrone.Common.Http.HttpException(new NzbDrone.Common.Http.HttpResponse(request, new NzbDrone.Common.Http.HttpHeader(), string.Empty, System.Net.HttpStatusCode.BadGateway)));

            var retries = Enumerable.Range(0, 10).Select(_ => Subject.Sync(_settings, _series)).ToList();

            retries.Should().Equal(true, true, true, true, true, true, true, true, true, false);
            NzbDrone.Test.Common.ExceptionVerification.ExpectedWarns(10);
        }

        [Test]
        public void should_stop_retrying_when_emptying_tankoubon_keeps_failing()
        {
            var request = new NzbDrone.Common.Http.HttpRequest("http://localhost:3000/api/tankoubons");
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetTankoubons(_settings))
                  .Throws(new NzbDrone.Common.Http.HttpException(new NzbDrone.Common.Http.HttpResponse(request, new NzbDrone.Common.Http.HttpHeader(), string.Empty, System.Net.HttpStatusCode.BadGateway)));

            var retries = Enumerable.Range(0, 10).Select(_ => Subject.Sync(_settings, _series)).ToList();

            retries.Should().Equal(true, true, true, true, true, true, true, true, true, false);
            NzbDrone.Test.Common.ExceptionVerification.ExpectedWarns(10);
        }

        [Test]
        public void should_stop_retrying_when_final_grouping_fails()
        {
            GivenFile(1);
            GivenFile(2, known: false);
            var request = new NzbDrone.Common.Http.HttpRequest("http://localhost:3000/api/tankoubons");
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetTankoubons(_settings))
                  .Throws(new NzbDrone.Common.Http.HttpException(new NzbDrone.Common.Http.HttpResponse(request, new NzbDrone.Common.Http.HttpHeader(), string.Empty, System.Net.HttpStatusCode.BadGateway)));

            var retries = Enumerable.Range(0, 11).Select(_ => Subject.Sync(_settings, _series)).ToList();

            retries.Take(10).Should().Equal(true, true, true, true, true, true, true, true, true, false);
            retries[10].Should().BeTrue();
            NzbDrone.Test.Common.ExceptionVerification.ExpectedWarns(1);
        }
    }
}
