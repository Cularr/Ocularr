using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class AlreadyImportedSpecificationFixture : CoreTest<AlreadyImportedSpecification>
    {
        private const int FIRST_CHAPTER_ID = 1;
        private const string TITLE = "Series.Title.V01C01.720p.ScanHD.x264-Ocularr";

        private Series _series;
        private QualityModel _hdtv720p;
        private QualityModel _hdtv1080p;
        private RemoteWork _remoteWork;
        private List<ChapterHistory> _history;

        [SetUp]
        public void Setup()
        {
            var singleChapterList = new List<Work>
                                    {
                                        new Work
                                        {
                                            Id = FIRST_CHAPTER_ID,
                                            VolumeNumber = 12,
                                            Number = 3,
                                            FileState = WorkFileState.Direct
                                        }
                                    };

            _series = Builder<Series>.CreateNew()
                                     .Build();

            _hdtv720p = new QualityModel(Quality.ScanMQ, new Revision(version: 1));
            _hdtv1080p = new QualityModel(Quality.ScanHQ, new Revision(version: 1));

            _remoteWork = new RemoteWork
            {
                Series = _series,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = _hdtv720p },
                Works = singleChapterList,
                Release = Builder<ReleaseInfo>.CreateNew()
                                              .Build()
            };

            _history = new List<ChapterHistory>();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(true);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindImportedGrabs(It.IsAny<int>()))
                  .Returns(() => _history.Where(g => g.EventType == ChapterHistoryEventType.Grabbed)
                                         .Select(g => (g, _history.Where(i => i.EventType == ChapterHistoryEventType.DownloadFolderImported && i.DownloadId == g.DownloadId)
                                                                  .MaxBy(i => i.Date)))
                                         .Where(p => p.Item2 != null)
                                         .ToList());
        }

        private void GivenCdhDisabled()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(false);
        }

        private void GivenHistoryItem(string downloadId, string sourceTitle, QualityModel quality, ChapterHistoryEventType eventType)
        {
            _history.Add(new ChapterHistory
            {
                DownloadId = downloadId,
                SourceTitle = sourceTitle,
                Quality = quality,
                Date = DateTime.UtcNow,
                EventType = eventType
            });
        }

        [Test]
        public void should_be_accepted_if_CDH_is_disabled()
        {
            GivenCdhDisabled();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_chapter_does_not_have_a_file()
        {
            _remoteWork.Works.First().FileState = WorkFileState.Missing;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_chapter_does_not_have_grabbed_event()
        {
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_chapter_does_not_have_imported_event()
        {
            GivenHistoryItem(Guid.NewGuid().ToString().ToUpper(), TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_grabbed_and_imported_quality_is_the_same()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _hdtv720p, ChapterHistoryEventType.DownloadFolderImported);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_grabbed_download_id_and_release_torrent_hash_is_unknown()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _hdtv1080p, ChapterHistoryEventType.DownloadFolderImported);

            _remoteWork.Release = Builder<TorrentInfo>.CreateNew()
                                                      .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                      .With(t => t.InfoHash = null)
                                                      .Build();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_grabbed_download_does_not_have_an_id()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(null, TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _hdtv1080p, ChapterHistoryEventType.DownloadFolderImported);

            _remoteWork.Release = Builder<TorrentInfo>.CreateNew()
                                                      .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                      .With(t => t.InfoHash = downloadId)
                                                      .Build();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_rejected_if_grabbed_download_id_matches_release_torrent_hash()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _hdtv1080p, ChapterHistoryEventType.DownloadFolderImported);

            _remoteWork.Release = Builder<TorrentInfo>.CreateNew()
                                                      .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                      .With(t => t.InfoHash = downloadId)
                                                      .Build();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_release_title_matches_grabbed_event_source_title()
        {
            var downloadId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(downloadId, TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);
            GivenHistoryItem(downloadId, TITLE, _hdtv1080p, ChapterHistoryEventType.DownloadFolderImported);

            _remoteWork.Release = Builder<TorrentInfo>.CreateNew()
                                                      .With(t => t.DownloadProtocol = DownloadProtocol.Torrent)
                                                      .With(t => t.InfoHash = downloadId)
                                                      .Build();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_newer_grab_of_same_release_was_not_imported()
        {
            var importedId = Guid.NewGuid().ToString().ToUpper();

            GivenHistoryItem(importedId, TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);
            GivenHistoryItem(importedId, TITLE, _hdtv1080p, ChapterHistoryEventType.DownloadFolderImported);
            GivenHistoryItem(Guid.NewGuid().ToString().ToUpper(), TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);

            _remoteWork.Release = Builder<ReleaseInfo>.CreateNew()
                                                      .With(r => r.Title = TITLE)
                                                      .Build();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_release_title_matches_grab_and_import_without_download_id()
        {
            GivenHistoryItem(null, TITLE, _hdtv720p, ChapterHistoryEventType.Grabbed);
            GivenHistoryItem(null, TITLE, _hdtv1080p, ChapterHistoryEventType.DownloadFolderImported);

            _remoteWork.Release = Builder<ReleaseInfo>.CreateNew()
                                                      .With(r => r.Title = TITLE)
                                                      .Build();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }
    }
}
