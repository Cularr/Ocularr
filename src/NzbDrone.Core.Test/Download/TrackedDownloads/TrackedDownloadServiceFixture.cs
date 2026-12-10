using System;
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
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadServiceFixture : CoreTest<TrackedDownloadService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find(It.IsAny<string>(), WorkHistoryEventType.Grabbed))
                  .Returns(new List<WorkHistory>());

            Mocker.SetConstant<IDownloadTitleParser>(Mocker.Resolve<DownloadTitleParser>());
        }

        private void GivenDownloadHistory()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<WorkHistory>()
                {
                 new WorkHistory()
                {
                     DownloadId = "35238",
                     SourceTitle = "Comic Series Vol.01",
                     SeriesId = 5,
                     WorkId = 4
                }
                });
        }

        [Test]
        public void should_track_downloads_using_the_source_title_if_it_cannot_be_found_using_the_download_title()
        {
            GivenDownloadHistory();

            var remoteWork = new RemoteWork
            {
                Series = new Series() { Id = 5 },
                Works = [new Work { Id = 4 }],
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    SeriesTitle = "Comic Series",
                    VolumeNumbers = [1]
                },
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.VolumeNumbers.Contains(1) && i.SeriesTitle == "Comic Series"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteWork);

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
            trackedDownload.RemoteWork.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Id.Should().Be(5);
            trackedDownload.RemoteWork.Works.First().Id.Should().Be(4);
            trackedDownload.RemoteWork.ParsedWorkInfo.VolumeNumbers.Should().Equal(1);
        }

        [Test]
        public void should_set_indexer()
        {
            var chapterHistory = new WorkHistory()
            {
                DownloadId = "35238",
                SourceTitle = "Comic Series Vol.01",
                SeriesId = 5,
                WorkId = 4,
                EventType = WorkHistoryEventType.Grabbed,
            };
            chapterHistory.Data.Add("indexer", "MyIndexer (Prowlarr)");
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<WorkHistory>()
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
                .Returns([indexerDefinition]);

            var remoteWork = new RemoteWork
            {
                Series = new Series() { Id = 5 },
                Works = [new Work { Id = 4 }],
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    SeriesTitle = "Comic Series",
                    VolumeNumbers = [1]
                },
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                .Returns(remoteWork);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "Comic.Series.V01.MULTi.ScanHD-RlsGroup",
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
            trackedDownload.RemoteWork.Should().NotBeNull();
            trackedDownload.RemoteWork.Release.Should().NotBeNull();
            trackedDownload.RemoteWork.Release.Indexer.Should().Be("MyIndexer (Prowlarr)");
        }

        [Test]
        public void should_parse_as_special_when_source_title_parsing_fails()
        {
            var remoteWork = new RemoteWork
            {
                Series = new Series() { Id = 5 },
                Works = [new Work { Id = 4 }],
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    SeriesTitle = "Comic Series",
                    VolumeNumbers = [0],
                    ChapterNumbers = [1]
                },
            };

            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<WorkHistory>()
                {
                 new WorkHistory()
                {
                     DownloadId = "35238",
                     SourceTitle = "Comic Series Special",
                     SeriesId = 5,
                     WorkId = 4
                }
                });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.VolumeNumbers.Contains(0) && i.SeriesTitle == "Comic Series"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteWork);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialChapterTitle(It.IsAny<ParsedWorkInfo>(), It.IsAny<string>(), It.IsAny<Guid>(), null, null))
                  .Returns(remoteWork.ParsedWorkInfo);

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
            trackedDownload.RemoteWork.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Id.Should().Be(5);
            trackedDownload.RemoteWork.Works.First().Id.Should().Be(4);
            trackedDownload.RemoteWork.ParsedWorkInfo.VolumeNumbers.Should().Equal(0);
        }

        [Test]
        public void should_parse_as_special_when_series_has_several_links_from_one_provider()
        {
            var remoteWork = new RemoteWork
            {
                Series = new Series() { Id = 5 },
                Works = new List<Work> { new Work { Id = 4 } },
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    SeriesTitle = "Comic Series",
                    VolumeNumbers = [0],
                    ChapterNumbers = new decimal[] { 1 }
                },
            };

            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<WorkHistory>()
                {
                 new WorkHistory()
                {
                     DownloadId = "35238",
                     SourceTitle = "Comic Series Special",
                     SeriesId = 5,
                     WorkId = 4
                }
                });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.VolumeNumbers.Contains(0) && i.SeriesTitle == "Comic Series"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteWork);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(5))
                  .Returns(remoteWork.Series);

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(5))
                  .Returns(new List<ExternalLink>
                  {
                      new ExternalLink { Name = "MyAnimeList", ExternalId = "1" },
                      new ExternalLink { Name = "MyAnimeList", ExternalId = "2" }
                  });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialChapterTitle(It.IsAny<ParsedWorkInfo>(), It.IsAny<string>(), It.IsAny<Guid>(), null, It.Is<Dictionary<string, string>>(d => d["MyAnimeList"] == "1")))
                  .Returns(remoteWork.ParsedWorkInfo);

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
            trackedDownload.RemoteWork.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Id.Should().Be(5);
            trackedDownload.RemoteWork.Works.First().Id.Should().Be(4);
            trackedDownload.RemoteWork.ParsedWorkInfo.VolumeNumbers.Should().Equal(0);
        }

        [Test]
        public void should_unmap_tracked_download_if_chapter_deleted()
        {
            GivenDownloadHistory();

            var remoteWork = new RemoteWork
            {
                Series = new Series() { Id = 5 },
                Works = new List<Work> { new Work { Id = 4 } },
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    SeriesTitle = "Comic Series",
                    VolumeNumbers = [1],
                    ChapterNumbers = new decimal[] { 1 }
                },
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(remoteWork);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<WorkHistory>());

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "Comic Series - V01C01",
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
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(default(RemoteWork));

            Subject.Handle(new WorkInfoRefreshedEvent(remoteWork.Series, new List<Work>(), new List<Work>(), remoteWork.Works));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteWork.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_chapters()
        {
            GivenDownloadHistory();

            var remoteWork = new RemoteWork
            {
                Series = new Series() { Id = 5 },
                Works = [new Work { Id = 4 }],
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    SeriesTitle = "Comic Series",
                    VolumeNumbers = [1],
                    ChapterNumbers = [1]
                },
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(default(RemoteWork));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "Comic Series - V01C01",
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
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(default(RemoteWork));

            Subject.Handle(new WorkInfoRefreshedEvent(remoteWork.Series, new List<Work>(), new List<Work>(), remoteWork.Works));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteWork.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_series()
        {
            GivenDownloadHistory();

            var remoteWork = new RemoteWork
            {
                Series = new Series() { Id = 5 },
                Works = [new Work { Id = 4 }],
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    SeriesTitle = "Comic Series",
                    VolumeNumbers = [1],
                    ChapterNumbers = [1]
                },
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(default(RemoteWork));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "Comic Series - V01C01",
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
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(default(RemoteWork));

            Subject.Handle(new SeriesDeletedEvent([remoteWork.Series], true, true));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteWork.Should().BeNull();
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

            var remoteWork = new RemoteWork
            {
                Series = new Series { Id = 5 },
                Works = [new Work { Id = 4 }],
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    SeriesTitle = "TV Series",
                    VolumeNumbers = [1]
                },
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.VolumeNumbers.Contains(1) && i.SeriesTitle == "TV Series"), It.IsAny<Series>()))
                .Returns(remoteWork);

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

            Subject.Handle(new ChapterGrabbedEvent(remoteWork) { DownloadId = "35238" });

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

            var remoteWork = new RemoteWork
            {
                Series = new Series { Id = 5 },
                Works = [new Work { Id = 4 }],
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    SeriesTitle = "TV Series",
                    VolumeNumbers = [1]
                },
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.VolumeNumbers.Contains(1) && i.SeriesTitle == "TV Series"), It.IsAny<Series>()))
                .Returns(remoteWork);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "TV Series - V01C01",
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
            trackedDownload.RemoteWork.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Should().NotBeNull();
            trackedDownload.RemoteWork.Series.Id.Should().Be(5);
            trackedDownload.RemoteWork.Works.First().Id.Should().Be(4);
            trackedDownload.RemoteWork.ParsedWorkInfo.VolumeNumbers.Should().Equal(1);
        }

        [Test]
        public void should_stop_tracking_downloads_missing_from_their_download_client()
        {
            GivenTrackedDownload(1, "present");
            GivenTrackedDownload(1, "missing");
            GivenTrackedDownload(2, "other");

            Subject.StopTrackingMissing(1, new List<string> { "present" });

            Subject.Find("present").Should().NotBeNull();
            Subject.Find("missing").Should().BeNull();
            Subject.Find("other").Should().NotBeNull();
        }

        private void GivenTrackedDownload(int downloadClientId, string downloadId)
        {
            var client = new DownloadClientDefinition
            {
                Id = downloadClientId,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "Unparsable",
                DownloadId = downloadId,
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id
                }
            };

            Subject.TrackDownload(client, item);
        }

        private void GivenTrackedDownloadForSeries(Series series, List<Series> ambiguousSeries = null)
        {
            GivenDownloadHistory();

            var remoteWork = new RemoteWork
                                {
                                    Series = series,
                                    AmbiguousSeries = ambiguousSeries ?? [],
                                    Works = [new Work { Id = 4 }],
                                    ParsedWorkInfo = new ParsedWorkInfo
                                                        {
                                                            SeriesTitle = "Comic Series",
                                                            VolumeNumbers = [1],
                                                            ChapterNumbers = [1]
                                                        }
                                };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(remoteWork);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "Comic.Series.V01.MULTi.ScanHD-RlsGroup",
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

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(new RemoteWork { Works = [] });
        }

        [Test]
        public void should_refresh_ambiguous_tracked_download_when_one_of_its_series_is_deleted()
        {
            var series = new Series { Id = 5, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000081189") };
            var otherSeries = new Series { Id = 6, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000081190") };

            GivenTrackedDownloadForSeries(null, [series, otherSeries]);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(new RemoteWork { Series = series, Works = [] });

            Subject.Handle(new SeriesDeletedEvent([otherSeries], false, false));

            Subject.GetTrackedDownloads().First().RemoteWork.Series.Should().Be(series);
        }

        [Test]
        public void should_refresh_tracked_download_when_added_series_shares_its_title()
        {
            var series = new Series { Id = 5, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000081189"), CleanTitle = "comicseries" };
            var addedSeries = new Series { Id = 6, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000081190"), CleanTitle = "comicseries" };

            GivenTrackedDownloadForSeries(series);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Guid>(), null, null))
                  .Returns(new RemoteWork { AmbiguousSeries = [series, addedSeries], Works = [] });

            Subject.Handle(new SeriesAddedEvent(addedSeries));

            var trackedDownload = Subject.GetTrackedDownloads().First();

            trackedDownload.RemoteWork.Series.Should().BeNull();
            trackedDownload.StatusMessages.Should().ContainSingle();
        }

        [Test]
        public void should_not_refresh_tracked_download_when_added_series_has_a_different_title()
        {
            var series = new Series { Id = 5, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000081189"), CleanTitle = "comicseries" };
            var addedSeries = new Series { Id = 6, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000081190"), CleanTitle = "othercomicseries" };

            GivenTrackedDownloadForSeries(series);

            Subject.Handle(new SeriesAddedEvent(addedSeries));

            Subject.GetTrackedDownloads().First().RemoteWork.Series.Should().Be(series);
        }
    }
}
