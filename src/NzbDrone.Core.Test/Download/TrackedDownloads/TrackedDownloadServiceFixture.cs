using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.TorrentRss;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadServiceFixture : CoreTest<TrackedDownloadService>
    {
        private void GivenDownloadHistory()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<ChapterHistory>()
                {
                 new ChapterHistory()
                {
                     DownloadId = "35238",
                     SourceTitle = "TV Series S01",
                     SeriesId = 5,
                     ChapterId = 4
                }
                });
        }

        [Test]
        public void should_track_downloads_using_the_source_title_if_it_cannot_be_found_using_the_download_title()
        {
            GivenDownloadHistory();

            var remoteChapter = new RemoteChapter
            {
                Series = new Series() { Id = 5 },
                Chapters = new List<Chapter> { new Chapter { Id = 4 } },
                ParsedChapterInfo = new ParsedChapterInfo()
                {
                    SeriesTitle = "TV Series",
                    VolumeNumber = 1
                },
                MappedVolumeNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedChapterInfo>(i => i.VolumeNumber == 1 && i.SeriesTitle == "TV Series"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteChapter);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "The torrent release folder",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteChapter.Should().NotBeNull();
            trackedDownload.RemoteChapter.Series.Should().NotBeNull();
            trackedDownload.RemoteChapter.Series.Id.Should().Be(5);
            trackedDownload.RemoteChapter.Chapters.First().Id.Should().Be(4);
            trackedDownload.RemoteChapter.ParsedChapterInfo.VolumeNumber.Should().Be(1);
            trackedDownload.RemoteChapter.MappedVolumeNumber.Should().Be(1);
        }

        [Test]
        public void should_set_indexer()
        {
            var chapterHistory = new ChapterHistory()
            {
                DownloadId = "35238",
                SourceTitle = "TV Series S01",
                SeriesId = 5,
                ChapterId = 4,
                EventType = ChapterHistoryEventType.Grabbed,
            };
            chapterHistory.Data.Add("indexer", "MyIndexer (Prowlarr)");
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<ChapterHistory>()
                {
                    chapterHistory
                });

            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Name = "MyIndexer (Prowlarr)",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Get(indexerDefinition.Id))
                .Returns(indexerDefinition);
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.All())
                .Returns(new List<IndexerDefinition>() { indexerDefinition });

            var remoteChapter = new RemoteChapter
            {
                Series = new Series() { Id = 5 },
                Chapters = new List<Chapter> { new Chapter { Id = 4 } },
                ParsedChapterInfo = new ParsedChapterInfo()
                {
                    SeriesTitle = "TV Series",
                    VolumeNumber = 1
                },
                MappedVolumeNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.IsAny<ParsedChapterInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                .Returns(remoteChapter);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV.Series.S01.MULTi.1080p.WEB.H265-RlsGroup",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteChapter.Should().NotBeNull();
            trackedDownload.RemoteChapter.Release.Should().NotBeNull();
            trackedDownload.RemoteChapter.Release.Indexer.Should().Be("MyIndexer (Prowlarr)");
        }

        [Test]
        public void should_parse_as_special_when_source_title_parsing_fails()
        {
            var remoteChapter = new RemoteChapter
            {
                Series = new Series() { Id = 5 },
                Chapters = new List<Chapter> { new Chapter { Id = 4 } },
                ParsedChapterInfo = new ParsedChapterInfo()
                {
                    SeriesTitle = "TV Series",
                    VolumeNumber = 0,
                    ChapterNumbers = new[] { 1 }
                },
                MappedVolumeNumber = 0
            };

            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<ChapterHistory>()
                {
                 new ChapterHistory()
                {
                     DownloadId = "35238",
                     SourceTitle = "TV Series Special",
                     SeriesId = 5,
                     ChapterId = 4
                }
                });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedChapterInfo>(i => i.VolumeNumber == 0 && i.SeriesTitle == "TV Series"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteChapter);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialChapterTitle(It.IsAny<ParsedChapterInfo>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                  .Returns(remoteChapter.ParsedChapterInfo);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "The torrent release folder",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteChapter.Should().NotBeNull();
            trackedDownload.RemoteChapter.Series.Should().NotBeNull();
            trackedDownload.RemoteChapter.Series.Id.Should().Be(5);
            trackedDownload.RemoteChapter.Chapters.First().Id.Should().Be(4);
            trackedDownload.RemoteChapter.ParsedChapterInfo.VolumeNumber.Should().Be(0);
            trackedDownload.RemoteChapter.MappedVolumeNumber.Should().Be(0);
        }

        [Test]
        public void should_unmap_tracked_download_if_chapter_deleted()
        {
            GivenDownloadHistory();

            var remoteChapter = new RemoteChapter
                                {
                                    Series = new Series() { Id = 5 },
                                    Chapters = new List<Chapter> { new Chapter { Id = 4 } },
                                    ParsedChapterInfo = new ParsedChapterInfo()
                                                        {
                                                            SeriesTitle = "TV Series",
                                                            VolumeNumber = 1,
                                                            ChapterNumbers = new[] { 1 }
                                                        },
                                    MappedVolumeNumber = 0
                                };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedChapterInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                  .Returns(remoteChapter);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<ChapterHistory>());

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Series - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                                     {
                                         Id = 1,
                                         Type = "Blackhole",
                                         Name = "Blackhole Client",
                                         Protocol = DownloadProtocol.Torrent
                                     }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedChapterInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                  .Returns(default(RemoteChapter));

            Subject.Handle(new ChapterInfoRefreshedEvent(remoteChapter.Series, new List<Chapter>(), new List<Chapter>(), remoteChapter.Chapters));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteChapter.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_chapters()
        {
            GivenDownloadHistory();

            var remoteChapter = new RemoteChapter
            {
                Series = new Series() { Id = 5 },
                Chapters = new List<Chapter> { new Chapter { Id = 4 } },
                ParsedChapterInfo = new ParsedChapterInfo()
                {
                    SeriesTitle = "TV Series",
                    VolumeNumber = 1,
                    ChapterNumbers = new[] { 1 }
                },
                MappedVolumeNumber = 0
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedChapterInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                  .Returns(default(RemoteChapter));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<ChapterHistory>());

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Series - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedChapterInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                  .Returns(default(RemoteChapter));

            Subject.Handle(new ChapterInfoRefreshedEvent(remoteChapter.Series, new List<Chapter>(), new List<Chapter>(), remoteChapter.Chapters));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteChapter.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_series()
        {
            GivenDownloadHistory();

            var remoteChapter = new RemoteChapter
            {
                Series = new Series() { Id = 5 },
                Chapters = new List<Chapter> { new Chapter { Id = 4 } },
                ParsedChapterInfo = new ParsedChapterInfo()
                {
                    SeriesTitle = "TV Series",
                    VolumeNumber = 1,
                    ChapterNumbers = new[] { 1 }
                },
                MappedVolumeNumber = 0
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedChapterInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                  .Returns(default(RemoteChapter));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<ChapterHistory>());

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Series - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedChapterInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), null))
                  .Returns(default(RemoteChapter));

            Subject.Handle(new SeriesDeletedEvent(new List<Series> { remoteChapter.Series }, true, true));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteChapter.Should().BeNull();
        }

        [Test]
        public void should_retrack_as_downloading_when_grabbed_again_after_being_imported()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([]);

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    SeriesId = 5,
                    EventType = DownloadHistoryEventType.DownloadImported,
                });

            var remoteChapter = new RemoteChapter
            {
                Series = new Series { Id = 5 },
                Chapters = [new Chapter { Id = 4 }],
                ParsedChapterInfo = new ParsedChapterInfo
                {
                    SeriesTitle = "TV Series",
                    VolumeNumber = 1
                },
                MappedVolumeNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedChapterInfo>(i => i.VolumeNumber == 1 && i.SeriesTitle == "TV Series"), It.IsAny<Series>()))
                .Returns(remoteChapter);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "TV Series - S01E01",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var imported = Subject.TrackDownload(client, item);
            imported.State.Should().Be(TrackedDownloadState.Imported);

            Subject.Handle(new ChapterGrabbedEvent(remoteChapter) { DownloadId = "35238" });

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    SeriesId = 5,
                    EventType = DownloadHistoryEventType.DownloadGrabbed,
                });

            var regrabbed = Subject.TrackDownload(client, item);
            regrabbed.State.Should().Be(TrackedDownloadState.Downloading);
        }

        [Test]
        public void should_track_downloads_using_the_series_id_for_already_imported_downloads()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([]);

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    SeriesId = 5,
                    EventType = DownloadHistoryEventType.DownloadImported,
                });

            var remoteChapter = new RemoteChapter
            {
                Series = new Series { Id = 5 },
                Chapters = [new Chapter { Id = 4 }],
                ParsedChapterInfo = new ParsedChapterInfo
                {
                    SeriesTitle = "TV Series",
                    VolumeNumber = 1
                },
                MappedVolumeNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedChapterInfo>(i => i.VolumeNumber == 1 && i.SeriesTitle == "TV Series"), It.IsAny<Series>()))
                .Returns(remoteChapter);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "TV Series - S01E01",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteChapter.Should().NotBeNull();
            trackedDownload.RemoteChapter.Series.Should().NotBeNull();
            trackedDownload.RemoteChapter.Series.Id.Should().Be(5);
            trackedDownload.RemoteChapter.Chapters.First().Id.Should().Be(4);
            trackedDownload.RemoteChapter.ParsedChapterInfo.VolumeNumber.Should().Be(1);
            trackedDownload.RemoteChapter.MappedVolumeNumber.Should().Be(1);
        }
    }
}
