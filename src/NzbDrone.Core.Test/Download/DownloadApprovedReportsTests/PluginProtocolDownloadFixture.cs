using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.IndexerTests.Protocols;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.DownloadApprovedReportsTests
{
    [TestFixture]
    public class PluginProtocolDownloadFixture : CoreTest<ProcessDownloadDecisions>
    {
        [SetUp]
        public void SetUp()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                  .Setup(v => v.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                  .Returns((List<DownloadDecision> v) => v);
        }

        private static DownloadDecision GivenDecision(int chapterId, DownloadProtocol protocol)
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.ScanMQ) },
                Works = new List<Work> { new Work { Id = chapterId } },
                Series = new Series { Id = 1 },
                Release = new ReleaseInfo { Title = $"Release {chapterId} {protocol}", PublishDate = DateTime.UtcNow, DownloadProtocol = protocol }
            };

            return new DownloadDecision(remoteWork);
        }

        [Test]
        public async Task should_only_skip_the_protocol_whose_client_failed()
        {
            var decisions = new List<DownloadDecision>
            {
                GivenDecision(1, SuwayomiTestProtocol.Suwayomi),
                GivenDecision(2, SuwayomiTestProtocol.Suwayomi),
                GivenDecision(3, DownloadProtocol.Usenet)
            };

            Mocker.GetMock<IDownloadService>()
                  .Setup(s => s.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == SuwayomiTestProtocol.Suwayomi), null))
                  .Throws(new DownloadClientUnavailableException("MangaBridge offline"));

            var result = await Subject.ProcessDecisions(decisions);

            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == SuwayomiTestProtocol.Suwayomi), null), Times.Once());
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == DownloadProtocol.Usenet), null), Times.Once());
            result.Pending.Where(d => d.RemoteWork.Release.DownloadProtocol == SuwayomiTestProtocol.Suwayomi).Should().HaveCount(2);
        }
    }
}
