using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.MediaFiles.TorrentInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.TorrentClientBaseTests
{
    [TestFixture]
    public class TorrentClientBaseFixture : DownloadClientFixtureBase<TestTorrentClient>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ITorrentFileInfoReader>()
                  .Setup(s => s.GetHashFromTorrentFile(It.IsAny<byte[]>()))
                  .Returns("HASH");

            InitLogging();
        }

        private IIndexer CreateIndexerWithFailDownloads(params FailDownloads[] failDownloads)
        {
            var indexer = CreateIndexer();

            indexer.Definition = new IndexerDefinition
            {
                Settings = new TestTorrentIndexerSettings
                {
                    RejectTorrentFilesWithBlockedExtensionsWhileGrabbing = true,
                    FailDownloads = failDownloads.Cast<int>().ToList()
                }
            };

            return indexer;
        }

        private void GivenTorrentFiles(params string[] fileNames)
        {
            Mocker.GetMock<ITorrentFileInfoReader>()
                  .Setup(s => s.GetFileNamesFromTorrentFile(It.IsAny<byte[]>()))
                  .Returns(new List<string>(fileNames));
        }

        [Test]
        public void should_blocklist_and_throw_when_torrent_contains_dangerous_file()
        {
            var remoteChapter = CreateRemoteChapter();
            var indexer = CreateIndexerWithFailDownloads(FailDownloads.Executables, FailDownloads.PotentiallyDangerous);

            GivenTorrentFiles("Droned.S01E01.Pilot.1080p.WEB-DL-DRONE.exe");

            Assert.ThrowsAsync<ReleaseBlockedException>(async () => await Subject.Download(remoteChapter, indexer));

            Mocker.GetMock<IBlocklistService>()
                  .Verify(s => s.Block(remoteChapter, It.IsAny<string>(), It.IsAny<string>()), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_blocklist_and_throw_when_torrent_contains_dangerous_file_when_preferring_torrent_files()
        {
            Subject.SetPreferTorrentFile(true);

            var remoteChapter = CreateRemoteChapter();
            var indexer = CreateIndexerWithFailDownloads(FailDownloads.Executables);

            GivenTorrentFiles("Droned.S01E01.Pilot.1080p.WEB-DL-DRONE.exe");

            Assert.ThrowsAsync<ReleaseBlockedException>(async () => await Subject.Download(remoteChapter, indexer));

            Mocker.GetMock<IBlocklistService>()
                  .Verify(s => s.Block(remoteChapter, It.IsAny<string>(), It.IsAny<string>()), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public async Task should_not_check_torrent_files_when_downloading_magnet_link()
        {
            var remoteChapter = CreateRemoteChapter();
            remoteChapter.Release.DownloadUrl = "magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a";

            await Subject.Download(remoteChapter, CreateIndexerWithFailDownloads(FailDownloads.Executables));

            Mocker.GetMock<ITorrentFileInfoReader>()
                  .Verify(s => s.GetFileNamesFromTorrentFile(It.IsAny<byte[]>()), Times.Never());
            Mocker.GetMock<IBlocklistService>()
                  .Verify(s => s.Block(It.IsAny<RemoteChapter>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public async Task should_not_check_torrent_files_when_fail_downloads_is_empty()
        {
            var remoteChapter = CreateRemoteChapter();
            var indexer = CreateIndexer();

            indexer.Definition = new IndexerDefinition
            {
                Settings = new TestTorrentIndexerSettings
                {
                    RejectTorrentFilesWithBlockedExtensionsWhileGrabbing = true,
                    FailDownloads = new List<int>()
                }
            };

            await Subject.Download(remoteChapter, indexer);

            Mocker.GetMock<ITorrentFileInfoReader>()
                  .Verify(s => s.GetFileNamesFromTorrentFile(It.IsAny<byte[]>()), Times.Never());
        }

        [Test]
        public async Task should_not_check_torrent_files_when_reject_setting_is_disabled()
        {
            var remoteChapter = CreateRemoteChapter();
            var indexer = CreateIndexer();

            indexer.Definition = new IndexerDefinition
            {
                Settings = new TestTorrentIndexerSettings
                {
                    RejectTorrentFilesWithBlockedExtensionsWhileGrabbing = false,
                    FailDownloads = new List<int> { (int)FailDownloads.Executables }
                }
            };

            await Subject.Download(remoteChapter, indexer);

            Mocker.GetMock<ITorrentFileInfoReader>()
                  .Verify(s => s.GetFileNamesFromTorrentFile(It.IsAny<byte[]>()), Times.Never());
        }

        [Test]
        public void should_blocklist_and_throw_when_user_defined_extension_matched_case_insensitively()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.UserRejectedExtensions)
                  .Returns("nfo");

            var remoteChapter = CreateRemoteChapter();
            var indexer = CreateIndexerWithFailDownloads(FailDownloads.UserDefinedExtensions);

            GivenTorrentFiles("Droned.S01E01.Pilot.1080p.WEB-DL-DRONE.NFO");

            Assert.ThrowsAsync<ReleaseBlockedException>(async () => await Subject.Download(remoteChapter, indexer));

            Mocker.GetMock<IBlocklistService>()
                  .Verify(s => s.Block(remoteChapter, It.IsAny<string>(), It.IsAny<string>()), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_include_all_rejection_groups_in_blocklist_message()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.UserRejectedExtensions)
                  .Returns("nfo");

            var remoteChapter = CreateRemoteChapter();
            var indexer = CreateIndexerWithFailDownloads(FailDownloads.Executables, FailDownloads.PotentiallyDangerous, FailDownloads.UserDefinedExtensions);

            GivenTorrentFiles(
                "Droned.S01E01.Pilot.1080p.WEB-DL-DRONE.mkv",
                "setup.exe",
                "payload.lnk",
                "info.nfo");

            Assert.ThrowsAsync<ReleaseBlockedException>(async () => await Subject.Download(remoteChapter, indexer));

            Mocker.GetMock<IBlocklistService>()
                  .Verify(
                      s => s.Block(
                          remoteChapter,
                          It.Is<string>(msg =>
                              msg.Contains("potentially dangerous") &&
                              msg.Contains("executables") &&
                              msg.Contains("user defined")),
                          It.IsAny<string>()),
                      Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public async Task should_not_blocklist_when_torrent_contains_only_safe_files()
        {
            var remoteChapter = CreateRemoteChapter();
            var indexer = CreateIndexerWithFailDownloads(FailDownloads.Executables, FailDownloads.PotentiallyDangerous);

            GivenTorrentFiles("Droned.S01E01.Pilot.1080p.WEB-DL-DRONE.mkv", "Sample/sample.mkv");

            await Subject.Download(remoteChapter, indexer);

            Mocker.GetMock<IBlocklistService>()
                  .Verify(s => s.Block(It.IsAny<RemoteChapter>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }
    }
}
