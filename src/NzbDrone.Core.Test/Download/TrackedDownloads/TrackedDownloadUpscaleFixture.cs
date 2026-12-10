using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadUpscaleFixture : CoreTest<TrackedDownloadService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find(It.IsAny<string>(), WorkHistoryEventType.Grabbed))
                  .Returns(new List<WorkHistory>());

            Mocker.SetConstant<IDownloadTitleParser>(Mocker.Resolve<DownloadTitleParser>());
        }

        private TrackedDownload Track(string title)
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), It.IsAny<SearchCriteriaBase>(), It.IsAny<Dictionary<string, string>>()))
                  .Returns<ParsedWorkInfo, Guid, SearchCriteriaBase, Dictionary<string, string>>((p, g, c, e) => new RemoteWork
                  {
                      ParsedWorkInfo = p,
                      Series = new Series { Id = 5 },
                      Works = new List<Work> { new Work { Id = 4 } }
                  });

            var client = new DownloadClientDefinition { Id = 1, Protocol = DownloadProtocol.Torrent };
            var item = new DownloadClientItem
            {
                Title = title,
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo { Protocol = client.Protocol, Id = client.Id, Name = client.Name }
            };

            return Subject.TrackDownload(client, item);
        }

        [Test]
        public void should_use_remapped_quality_for_queued_upscale()
        {
            var trackedDownload = Track("Series Title v07 Digital FHD Upscaled");

            trackedDownload.RemoteWork.ParsedWorkInfo.Quality.Quality.Source.Should().Be(QualitySource.WebRip);
        }

        [Test]
        public void should_keep_quality_for_queued_release_without_marker()
        {
            var trackedDownload = Track("Series Title v07 Digital FHD");

            trackedDownload.RemoteWork.ParsedWorkInfo.Quality.Quality.Should().Be(QualityParser.ParseQuality("Series Title v07 Digital FHD").Quality);
        }
    }
}
