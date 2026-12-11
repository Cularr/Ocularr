using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download.DownloadApprovedReportsTests
{
    [TestFixture]
    public class DownloadApprovedFixture : CoreTest<ProcessDownloadDecisions>
    {
        [SetUp]
        public void SetUp()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSharedSeriesWorks(It.IsAny<RemoteWork>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                .Setup(v => v.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                .Returns<List<DownloadDecision>>(v => v);
        }

        private Work GetChapter(int id)
        {
            return Builder<Work>.CreateNew()
                            .With(e => e.Id = id)
                            .With(e => e.Number = id)
                            .Build();
        }

        private RemoteWork GetRemoteWork(List<Work> chapters, QualityModel quality, DownloadProtocol? downloadProtocol = null)
        {
            var remoteWork = new RemoteWork();
            remoteWork.ParsedWorkInfo = new ParsedWorkInfo();
            remoteWork.ParsedWorkInfo.Quality = quality;

            remoteWork.Works = new List<Work>();
            remoteWork.Works.AddRange(chapters);

            remoteWork.Release = new ReleaseInfo();
            remoteWork.Release.DownloadProtocol = downloadProtocol ?? DownloadProtocol.Usenet;
            remoteWork.Release.PublishDate = DateTime.UtcNow;

            remoteWork.Series = Builder<Series>.CreateNew()
                .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                .Build();

            return remoteWork;
        }

        [Test]
        public async Task should_download_report_if_chapter_was_not_already_downloaded()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_only_download_a_shared_work_once_for_two_series()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var inSeries = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            var inMagazine = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            inMagazine.Series.Id = 2;

            await Subject.ProcessDecisions(new List<DownloadDecision> { new DownloadDecision(inSeries), new DownloadDecision(inMagazine) });

            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_download_each_chapter_part_of_a_shared_work_for_two_series()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var part1 = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            part1.ParsedWorkInfo.IsChapterPart = true;
            part1.ParsedWorkInfo.ChapterPart = 1;
            var part2 = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            part2.ParsedWorkInfo.IsChapterPart = true;
            part2.ParsedWorkInfo.ChapterPart = 2;
            part2.Series.Id = 2;

            await Subject.ProcessDecisions(new List<DownloadDecision> { new DownloadDecision(part1), new DownloadDecision(part2) });

            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Exactly(2));
        }

        [Test]
        public async Task should_download_a_shared_work_again_when_the_other_series_wants_better()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var inSeries = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            var inMagazine = GetRemoteWork(chapters, new QualityModel(Quality.RetailMQ));
            inMagazine.Series.Id = 2;

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.CutoffNotMet(It.IsAny<QualityProfile>(), It.IsAny<QualityModel>(), It.IsAny<List<NzbDrone.Core.CustomFormats.CustomFormat>>(), It.IsAny<QualityModel>()))
                  .Returns(true);

            await Subject.ProcessDecisions(new List<DownloadDecision> { new DownloadDecision(inSeries), new DownloadDecision(inMagazine) });

            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Exactly(2));
        }

        [Test]
        public async Task should_not_download_a_shared_proper_again_when_propers_are_not_upgraded()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var inSeries = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            var inMagazine = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ, new Revision(2)));
            inMagazine.Series.Id = 2;

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.CutoffNotMet(It.IsAny<QualityProfile>(), It.IsAny<QualityModel>(), It.IsAny<List<NzbDrone.Core.CustomFormats.CustomFormat>>(), It.IsAny<QualityModel>()))
                  .Returns(true);

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsRevisionUpgrade(It.IsAny<QualityModel>(), It.IsAny<QualityModel>()))
                  .Returns(true);

            Mocker.GetMock<NzbDrone.Core.Configuration.IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotUpgrade);

            await Subject.ProcessDecisions(new List<DownloadDecision> { new DownloadDecision(inSeries), new DownloadDecision(inMagazine) });

            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_only_download_chapter_once()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_download_each_chapter_part_of_a_chapter()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var part1 = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            part1.ParsedWorkInfo.IsChapterPart = true;
            part1.ParsedWorkInfo.ChapterPart = 1;

            var part2 = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));
            part2.ParsedWorkInfo.IsChapterPart = true;
            part2.ParsedWorkInfo.ChapterPart = 2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(part1));
            decisions.Add(new DownloadDecision(part2));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Exactly(2));
        }

        [Test]
        public async Task should_not_download_if_any_chapter_was_already_downloaded()
        {
            var remoteWork1 = GetRemoteWork(
                                                    new List<Work> { GetChapter(1) },
                                                    new QualityModel(Quality.ScanMQ));

            var remoteWork2 = GetRemoteWork(
                                                    new List<Work> { GetChapter(1), GetChapter(2) },
                                                    new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_return_downloaded_reports()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(1);
        }

        [Test]
        public async Task should_return_all_downloaded_reports()
        {
            var remoteWork1 = GetRemoteWork(
                                                    new List<Work> { GetChapter(1) },
                                                    new QualityModel(Quality.ScanMQ));

            var remoteWork2 = GetRemoteWork(
                                                    new List<Work> { GetChapter(2) },
                                                    new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(2);
        }

        [Test]
        public async Task should_only_return_downloaded_reports()
        {
            var remoteWork1 = GetRemoteWork(
                                                    new List<Work> { GetChapter(1) },
                                                    new QualityModel(Quality.ScanMQ));

            var remoteWork2 = GetRemoteWork(
                                                    new List<Work> { GetChapter(2) },
                                                    new QualityModel(Quality.ScanMQ));

            var remoteWork3 = GetRemoteWork(
                                                    new List<Work> { GetChapter(2) },
                                                    new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));
            decisions.Add(new DownloadDecision(remoteWork3));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(2);
        }

        [Test]
        public async Task should_not_add_to_downloaded_list_when_download_fails()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.IsAny<RemoteWork>(), null)).Throws(new Exception());

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_return_an_empty_list_when_none_are_approved()
        {
            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(null, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!")));
            decisions.Add(new DownloadDecision(null, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!")));

            Subject.GetQualifiedReports(decisions).Should().BeEmpty();
        }

        [Test]
        public async Task should_not_grab_if_pending()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Never());
        }

        [Test]
        public async Task should_not_add_to_pending_if_chapter_was_grabbed()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IPendingReleaseService>().Verify(v => v.AddMany(It.IsAny<List<Tuple<DownloadDecision, PendingReleaseReason>>>()), Times.Never());
        }

        [Test]
        public async Task should_add_to_pending_even_if_already_added_to_pending()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));
            decisions.Add(new DownloadDecision(remoteWork, new DownloadRejection(DownloadRejectionReason.Unknown, "Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IPendingReleaseService>().Verify(v => v.AddMany(It.IsAny<List<Tuple<DownloadDecision, PendingReleaseReason>>>()), Times.Once());
        }

        [Test]
        public async Task should_add_to_failed_if_already_failed_for_that_protocol()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.IsAny<RemoteWork>(), null))
                  .Throws(new DownloadClientUnavailableException("Download client failed"));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_not_add_to_failed_if_failed_for_a_different_protocol()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ), DownloadProtocol.Usenet);
            var remoteWork2 = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ), DownloadProtocol.Torrent);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork2));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == DownloadProtocol.Usenet), null))
                  .Throws(new DownloadClientUnavailableException("Download client failed"));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == DownloadProtocol.Usenet), null), Times.Once());
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == DownloadProtocol.Torrent), null), Times.Once());
        }

        [Test]
        public async Task should_add_to_rejected_if_release_unavailable_on_indexer()
        {
            var chapters = new List<Work> { GetChapter(1) };
            var remoteWork = GetRemoteWork(chapters, new QualityModel(Quality.ScanMQ));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            Mocker.GetMock<IDownloadService>()
                  .Setup(s => s.DownloadReport(It.IsAny<RemoteWork>(), null))
                  .Throws(new ReleaseUnavailableException(remoteWork.Release, "That 404 Error is not just a Quirk"));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().BeEmpty();
            result.Rejected.Should().NotBeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
