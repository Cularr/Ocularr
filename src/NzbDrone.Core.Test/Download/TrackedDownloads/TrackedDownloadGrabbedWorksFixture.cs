using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadGrabbedWorksFixture : CoreTest<TrackedDownloadService>
    {
        private Series _series;
        private Work _english;
        private DownloadClientItem _item;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 5 };
            _english = new Work { Id = 2, Kind = WorkKind.Volume, Number = 8 };
            var japanese = new Work { Id = 1, Kind = WorkKind.Volume, Number = 8 };
            var parsed = new ParsedWorkInfo { SeriesTitle = "Series Title", VolumeNumbers = [8] };
            _item = new DownloadClientItem
            {
                Title = "Series Title v08",
                DownloadId = "download",
                DownloadClientInfo = new DownloadClientItemClientInfo { Protocol = DownloadProtocol.Torrent, Id = 1 }
            };

            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.ParseTitle(_item))
                  .Returns(parsed);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(parsed, Guid.Empty, null, null))
                  .Returns(() => new RemoteWork { Series = _series, Works = new List<Work> { japanese }, ParsedWorkInfo = parsed });

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId("download"))
                  .Returns(new List<WorkHistory>());

            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.PreferGrabbedWorks(_item, It.IsAny<RemoteWork>()))
                  .Returns<DownloadClientItem, RemoteWork>((_, remoteWork) =>
                  {
                      remoteWork.Works = new List<Work> { _english };
                      return remoteWork;
                  });
        }

        [Test]
        public void should_track_grabbed_edition_of_volume()
        {
            Subject.TrackDownload(new DownloadClientDefinition { Id = 1, Protocol = DownloadProtocol.Torrent }, _item)
                   .RemoteWork.Works.Should().Equal(_english);
        }

        [Test]
        public void should_keep_grabbed_edition_after_series_edit()
        {
            Subject.TrackDownload(new DownloadClientDefinition { Id = 1, Protocol = DownloadProtocol.Torrent }, _item);

            Subject.Handle(new SeriesEditedEvent(_series, _series));

            Subject.Find("download").RemoteWork.Works.Should().Equal(_english);
        }
    }
}
