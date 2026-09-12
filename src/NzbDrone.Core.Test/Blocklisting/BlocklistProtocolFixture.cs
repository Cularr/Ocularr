using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.IndexerTests.Protocols;

namespace NzbDrone.Core.Test.Blocklisting
{
    [TestFixture]
    public class BlocklistProtocolFixture : CoreTest<BlocklistService>
    {
        private class SuwayomiBlocklist : BaseBlocklist<SuwayomiTestProtocol>
        {
            public SuwayomiBlocklist(IBlocklistRepository blocklistRepository)
                : base(blocklistRepository)
            {
            }

            protected override bool IsSame(Blocklist item, ReleaseInfo release)
            {
                return item.Indexer == release.Indexer;
            }
        }

        private ReleaseInfo _release;
        private Blocklist _stored;

        [SetUp]
        public void Setup()
        {
            var published = DateTime.UtcNow.AddDays(-1);

            _release = new ReleaseInfo { Title = "Series v01", Indexer = "MangaBridge", DownloadProtocol = SuwayomiTestProtocol.Suwayomi, PublishDate = published };
            _stored = new Blocklist { SourceTitle = _release.Title, Indexer = "MangaBridge", Protocol = SuwayomiTestProtocol.Suwayomi, PublishedDate = published };

            Mocker.SetConstant<IEnumerable<IBlocklistForProtocol>>(new IBlocklistForProtocol[] { Mocker.Resolve<TorrentBlocklist>() });
            Mocker.GetMock<IBlocklistRepository>().Setup(r => r.BlocklistedByTitle(1, _release.Title)).Returns(() => new List<Blocklist> { _stored });
        }

        [Test]
        public void should_use_universal_blocklist_for_protocol_without_handler()
        {
            Subject.Blocklisted(1, _release).Should().BeTrue();

            _stored.PublishedDate = _release.PublishDate.AddHours(1);
            Subject.Blocklisted(1, _release).Should().BeFalse();
        }

        [Test]
        public void should_not_match_entries_of_another_protocol()
        {
            _stored.Protocol = DownloadProtocol.Usenet;

            Subject.Blocklisted(1, _release).Should().BeFalse();
        }

        [Test]
        public void should_use_plugin_blocklist_matching()
        {
            Mocker.SetConstant<IEnumerable<IBlocklistForProtocol>>(new IBlocklistForProtocol[] { new SuwayomiBlocklist(Mocker.Resolve<IBlocklistRepository>()) });
            _stored.PublishedDate = _release.PublishDate.AddHours(1);

            Subject.Blocklisted(1, _release).Should().BeTrue();
        }

        [Test]
        public void should_store_failed_plugin_download_with_its_protocol()
        {
            var message = new DownloadFailedEvent { SeriesId = 1, ChapterIds = new List<int> { 1 }, SourceTitle = _release.Title, Quality = new QualityModel(Quality.ScanMQ) };
            message.Data.Add("publishedDate", DateTime.UtcNow.ToString("s") + "Z");
            message.Data.Add("protocol", "suwayomi");

            Subject.Handle(message);

            Mocker.GetMock<IBlocklistRepository>().Verify(r => r.Insert(It.Is<Blocklist>(b => b.Protocol == SuwayomiTestProtocol.Suwayomi && b.TorrentInfoHash == null)), Times.Once());
        }

        [Test]
        public void should_keep_torrent_hash_for_torrents()
        {
            var message = new DownloadFailedEvent { SeriesId = 1, ChapterIds = new List<int> { 1 }, SourceTitle = _release.Title, Quality = new QualityModel(Quality.ScanMQ) };
            message.Data.Add("publishedDate", DateTime.UtcNow.ToString("s") + "Z");
            message.Data.Add("protocol", "2");
            message.Data.Add("torrentInfoHash", "abc");

            Subject.Handle(message);

            Mocker.GetMock<IBlocklistRepository>().Verify(r => r.Insert(It.Is<Blocklist>(b => b.Protocol == DownloadProtocol.Torrent && b.TorrentInfoHash == "abc")), Times.Once());
        }

        [Test]
        public void should_match_usenet_entries_for_release_without_protocol()
        {
            _release.DownloadProtocol = DownloadProtocol.Unknown;
            _stored.Protocol = DownloadProtocol.Usenet;

            Subject.Blocklisted(1, _release).Should().BeTrue();
        }

        [Test]
        public void should_keep_tracked_torrent_hash_when_failed_download_has_no_protocol()
        {
            var message = new DownloadFailedEvent
            {
                SeriesId = 1,
                ChapterIds = new List<int> { 1 },
                SourceTitle = _release.Title,
                Quality = new QualityModel(Quality.ScanMQ),
                TrackedDownload = new TrackedDownload { Protocol = DownloadProtocol.Torrent, DownloadItem = new DownloadClientItem { DownloadId = "HASH" } }
            };
            message.Data.Add("publishedDate", DateTime.UtcNow.ToString("s") + "Z");

            Subject.Handle(message);

            Mocker.GetMock<IBlocklistRepository>().Verify(r => r.Insert(It.Is<Blocklist>(b => b.TorrentInfoHash == "HASH" && b.Protocol == DownloadProtocol.Unknown)), Times.Once());
        }
    }
}
