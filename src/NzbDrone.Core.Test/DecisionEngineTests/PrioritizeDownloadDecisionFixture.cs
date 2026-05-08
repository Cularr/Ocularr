using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class PrioritizeDownloadDecisionFixture : CoreTest<DownloadDecisionPriorizationService>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            _series = Builder<Series>.CreateNew()
                .With(e => e.PagesPerChapter = 60)
                .With(e => e.QualityProfile = new QualityProfile
                {
                    Items = Qualities.QualityFixture.GetDefaultQualities()
                })
                .Build();
        }

        private void GivenPreferredSize(QualityProfile qualityProfile, double? size)
        {
            foreach (var qualityOrGroup in qualityProfile.Items)
            {
                if (qualityOrGroup.Quality != null)
                {
                    qualityOrGroup.PreferredSize = size;
                }
                else
                {
                    qualityOrGroup.Items.ForEach(i => i.PreferredSize = size);
                }
            }
        }

        private Chapter GivenChapter(int id)
        {
            return Builder<Chapter>.CreateNew()
                            .With(e => e.Id = id)
                            .With(e => e.ChapterNumber = id)
                            .Build();
        }

        private RemoteChapter GivenRemoteChapter(List<Chapter> chapters, QualityModel quality, Language language, int age = 0, long size = 0, DownloadProtocol downloadProtocol = DownloadProtocol.Usenet, int indexerPriority = 25)
        {
            var remoteChapter = new RemoteChapter();
            remoteChapter.ParsedChapterInfo = new ParsedChapterInfo();
            remoteChapter.ParsedChapterInfo.Quality = quality;
            remoteChapter.ParsedChapterInfo.Languages = new List<Language> { language };

            remoteChapter.Chapters = new List<Chapter>();
            remoteChapter.Chapters.AddRange(chapters);

            remoteChapter.Release = new ReleaseInfo();
            remoteChapter.Release.PublishDate = DateTime.Now.AddDays(-age);
            remoteChapter.Release.Size = size;
            remoteChapter.Release.DownloadProtocol = downloadProtocol;
            remoteChapter.Release.IndexerPriority = indexerPriority;

            remoteChapter.Series = _series;

            return remoteChapter;
        }

        private void GivenPreferredDownloadProtocol(DownloadProtocol downloadProtocol)
        {
            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile
                  {
                      PreferredProtocol = downloadProtocol
                  });
        }

        [Test]
        public void should_put_reals_before_non_reals()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ, new Revision(version: 1, real: 0)), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ, new Revision(version: 1, real: 1)), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Revision.Real.Should().Be(1);
        }

        [Test]
        public void should_put_propers_before_non_propers()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ, new Revision(version: 1)), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ, new Revision(version: 2)), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_put_higher_quality_before_lower()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanLQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Quality.Should().Be(Quality.ScanMQ);
        }

        [Test]
        public void should_order_by_lowest_number_of_chapters()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(2) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Chapters.First().ChapterNumber.Should().Be(1);
        }

        [Test]
        public void should_order_by_lowest_number_of_chapters_with_multiple_chapters()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(2), GivenChapter(3) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1), GivenChapter(2) }, new QualityModel(Quality.ScanMQ), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Chapters.First().ChapterNumber.Should().Be(1);
        }

        [Test]
        public void should_order_by_age_then_largest_rounded_to_200mb()
        {
            var remoteChapterSd = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanLQ), Language.English, size: 100.Megabytes(), age: 1);
            var remoteChapterHdSmallOld = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 1200.Megabytes(), age: 1000);
            var remoteChapterSmallYoung = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 1250.Megabytes(), age: 10);
            var remoteChapterHdLargeYoung = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 3000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapterSd));
            decisions.Add(new DownloadDecision(remoteChapterHdSmallOld));
            decisions.Add(new DownloadDecision(remoteChapterSmallYoung));
            decisions.Add(new DownloadDecision(remoteChapterHdLargeYoung));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Should().Be(remoteChapterHdLargeYoung);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_if_both_under()
        {
            // 200 MB/Min * 60 Min PageCount = 12000 MB
            GivenPreferredSize(_series.QualityProfile.Value, 200);

            var remoteChapterSmall = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 1200.Megabytes(), age: 1);
            var remoteChapterLarge = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 10000.Megabytes(), age: 1);

            remoteChapterSmall.Chapters[0].PageCount = 60;
            remoteChapterLarge.Chapters[0].PageCount = 60;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapterSmall));
            decisions.Add(new DownloadDecision(remoteChapterLarge));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Should().Be(remoteChapterLarge);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_if_preferred_is_in_between()
        {
            // 46 MB/Min * 60 Min PageCount = 6900 MB
            GivenPreferredSize(_series.QualityProfile.Value, 46);

            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 500.Megabytes(), age: 1);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 2000.Megabytes(), age: 1);
            var remoteChapter3 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 3000.Megabytes(), age: 1);
            var remoteChapter4 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 5000.Megabytes(), age: 1);

            remoteChapter1.Chapters[0].PageCount = 60;
            remoteChapter2.Chapters[0].PageCount = 60;
            remoteChapter3.Chapters[0].PageCount = 60;
            remoteChapter4.Chapters[0].PageCount = 60;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));
            decisions.Add(new DownloadDecision(remoteChapter3));
            decisions.Add(new DownloadDecision(remoteChapter4));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Should().Be(remoteChapter3);
        }

        [Test]
        public void should_order_by_youngest()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, age: 10);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, age: 5);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Should().Be(remoteChapter2);
        }

        [Test]
        public void should_not_throw_if_no_chapters_are_found()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 500.Megabytes());
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, size: 500.Megabytes());

            remoteChapter1.Chapters = new List<Chapter>();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            Subject.PrioritizeDecisions(decisions);
        }

        [Test]
        public void should_put_usenet_above_torrent_when_usenet_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Release.DownloadProtocol.Should().Be(DownloadProtocol.Usenet);
        }

        [Test]
        public void should_put_torrent_above_usenet_when_torrent_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Torrent);

            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English, downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Release.DownloadProtocol.Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_prefer_volume_pack_above_single_chapter()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1), GivenChapter(2) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            remoteChapter1.ParsedChapterInfo.FullVolume = true;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_prefer_multichapter_over_single_chapter_for_sequential()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1), GivenChapter(2) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            remoteChapter1.Series.Ordering = Order.Sequential;
            remoteChapter2.Series.Ordering = Order.Sequential;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Chapters.Count.Should().Be(remoteChapter1.Chapters.Count);
        }

        [Test]
        public void should_prefer_single_chapter_over_multi_chapter_for_non_sequential()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1), GivenChapter(2) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Chapters.Count.Should().Be(remoteChapter2.Chapters.Count);
        }

        [Test]
        public void should_prefer_none_split_chapter_over_split_when_other_values_are_equal()
        {
            var splitChapter = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);
            var regularChapter = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            splitChapter.ParsedChapterInfo.IsSplitChapter = true;
            regularChapter.ParsedChapterInfo.IsSplitChapter = false;

            var decisions = new List<DownloadDecision>
            {
                new DownloadDecision(regularChapter),
                new DownloadDecision(splitChapter)
            };

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);

            qualifiedReports.First().RemoteChapter.Should().Be(regularChapter);
        }

        [Test]
        public void should_keep_order_when_both_are_split_chapters_and_all_else_equal()
        {
            var splitChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);
            var splitChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            splitChapter1.ParsedChapterInfo.IsSplitChapter = true;
            splitChapter2.ParsedChapterInfo.IsSplitChapter = true;

            var decisions = new List<DownloadDecision>
            {
                new DownloadDecision(splitChapter1),
                new DownloadDecision(splitChapter2)
            };

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);

            qualifiedReports.First().RemoteChapter.Should().Be(splitChapter1);
        }

        [Test]
        public void should_prefer_releases_with_more_seeders()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 100;

            remoteChapter1.Release = torrentInfo1;
            remoteChapter2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteChapter.Release).Seeders.Should().Be(torrentInfo2.Seeders);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_given_equal_number_of_seeds()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Peers = 100;

            remoteChapter1.Release = torrentInfo1;
            remoteChapter2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteChapter.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_no_seeds()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 0;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 0;
            torrentInfo2.Peers = 100;

            remoteChapter1.Release = torrentInfo1;
            remoteChapter2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteChapter.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_first_release_if_peers_and_size_are_too_similar()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 1000;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteChapter1.Release = torrentInfo1;
            remoteChapter2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteChapter.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_prefer_first_release_if_age_and_size_are_too_similar()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.English);

            remoteChapter1.Release.PublishDate = DateTime.UtcNow.AddDays(-100);
            remoteChapter1.Release.Size = 200.Megabytes();

            remoteChapter2.Release.PublishDate = DateTime.UtcNow.AddDays(-150);
            remoteChapter2.Release.Size = 250.Megabytes();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Release.Should().Be(remoteChapter1.Release);
        }

        [Test]
        public void should_prefer_quality_over_the_number_of_peers()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.HybridHQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanLQ), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 100;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteChapter1.Release = torrentInfo1;
            remoteChapter2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteChapter.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_put_higher_quality_before_lower_always()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanLQ), Language.French);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ), Language.German);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Quality.Should().Be(Quality.ScanMQ);
        }

        [Test]
        public void should_prefer_higher_score_over_lower_score()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ), Language.English);

            remoteChapter1.CustomFormatScore = 10;
            remoteChapter2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_prefer_and_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(2)), Language.English);

            remoteChapter1.CustomFormatScore = 10;
            remoteChapter2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_do_not_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(2)), Language.English);

            remoteChapter1.CustomFormatScore = 10;
            remoteChapter2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_score_over_proper_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(2)), Language.English);

            remoteChapter1.CustomFormatScore = 10;
            remoteChapter2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Quality.Should().Be(Quality.RetailHQ);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteChapter.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void should_prefer_score_over_real_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1, 0)), Language.English);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1, 1)), Language.English);

            remoteChapter1.CustomFormatScore = 10;
            remoteChapter2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteChapter1));
            decisions.Add(new DownloadDecision(remoteChapter2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Quality.Should().Be(Quality.RetailHQ);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteChapter.ParsedChapterInfo.Quality.Revision.Real.Should().Be(0);
            qualifiedReports.First().RemoteChapter.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void sort_download_decisions_based_on_indexer_priority()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English, indexerPriority: 25);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English, indexerPriority: 50);
            var remoteChapter3 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English, indexerPriority: 1);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteChapter1), new DownloadDecision(remoteChapter2), new DownloadDecision(remoteChapter3) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Should().Be(remoteChapter3);
            qualifiedReports.Skip(1).First().RemoteChapter.Should().Be(remoteChapter1);
            qualifiedReports.Last().RemoteChapter.Should().Be(remoteChapter2);
        }

        [Test]
        public void ensure_download_decisions_indexer_priority_is_not_perfered_over_quality()
        {
            var remoteChapter1 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanMQ, new Revision(1)), Language.English, indexerPriority: 25);
            var remoteChapter2 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English, indexerPriority: 50);
            var remoteChapter3 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.ScanLQ, new Revision(1)), Language.English, indexerPriority: 1);
            var remoteChapter4 = GivenRemoteChapter(new List<Chapter> { GivenChapter(1) }, new QualityModel(Quality.RetailHQ, new Revision(1)), Language.English, indexerPriority: 25);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteChapter1), new DownloadDecision(remoteChapter2), new DownloadDecision(remoteChapter3), new DownloadDecision(remoteChapter4) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteChapter.Should().Be(remoteChapter4);
            qualifiedReports.Skip(1).First().RemoteChapter.Should().Be(remoteChapter2);
            qualifiedReports.Skip(2).First().RemoteChapter.Should().Be(remoteChapter1);
            qualifiedReports.Last().RemoteChapter.Should().Be(remoteChapter3);
        }
    }
}
