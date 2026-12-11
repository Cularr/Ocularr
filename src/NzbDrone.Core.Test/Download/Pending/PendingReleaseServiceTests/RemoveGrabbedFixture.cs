using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemoveGrabbedFixture : CoreTest<PendingReleaseService>
    {
        private DownloadDecision _temporarilyRejected;
        private Series _series;
        private Work _chapter;
        private QualityProfile _profile;
        private ReleaseInfo _release;
        private ParsedWorkInfo _parsedWorkInfo;
        private RemoteWork _remoteWork;
        private List<PendingRelease> _heldReleases;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            _series = Builder<Series>.CreateNew()
                                     .Build();

            _chapter = Builder<Work>.CreateNew()
                                    .Build();

            _profile = new QualityProfile
            {
                Name = "Test",
                Cutoff = Quality.ScanMQ.Id,
                Items = new List<QualityProfileQualityItem>
                                   {
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.ScanMQ },
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.RetailMQ },
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.HybridMQ }
                                   },
            };

            _series.QualityProfile = _profile;

            _release = Builder<ReleaseInfo>.CreateNew().Build();

            _parsedWorkInfo = Builder<ParsedWorkInfo>.CreateNew()
                                                     .With(h => h.Quality = new QualityModel(Quality.ScanMQ))
                                                     .With(h => h.ReleaseDate = null)
                                                     .Build();

            _remoteWork = new RemoteWork();
            _remoteWork.Works = new List<Work> { _chapter };
            _remoteWork.Series = _series;
            _remoteWork.ParsedWorkInfo = _parsedWorkInfo;
            _remoteWork.Release = _release;

            _temporarilyRejected = new DownloadDecision(_remoteWork, new DownloadRejection(DownloadRejectionReason.MinimumAgeDelay, "Temp Rejected", RejectionType.Temporary));

            _heldReleases = new List<PendingRelease>();

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_heldReleases);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.AllBySeriesId(It.IsAny<int>()))
                  .Returns<int>(i => _heldReleases.Where(v => v.SeriesId == i).ToList());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<int>()))
                  .Returns(_series);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Series> { _series });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>()))
                  .Returns(new RemoteWork { Works = new List<Work> { _chapter } });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _series))
                  .Returns(new List<Work> { _chapter });

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                  .Setup(s => s.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                  .Returns((List<DownloadDecision> d) => d);
        }

        private void GivenHeldRelease(QualityModel quality)
        {
            var parsedWorkInfo = _parsedWorkInfo.JsonClone();
            parsedWorkInfo.Quality = quality;

            var heldReleases = Builder<PendingRelease>.CreateListOfSize(1)
                                                      .All()
                                                      .With(h => h.SeriesId = _series.Id)
                                                      .With(h => h.Release = _release.JsonClone())
                                                      .With(h => h.ParsedWorkInfo = parsedWorkInfo)
                                                      .Build();

            _heldReleases.AddRange(heldReleases);
        }

        private void InitializeReleases()
        {
            Subject.Handle(new ApplicationStartedEvent());
        }

        [Test]
        public void should_delete_if_the_grabbed_quality_is_the_same()
        {
            GivenHeldRelease(_parsedWorkInfo.Quality);

            InitializeReleases();
            Subject.Handle(new ChapterGrabbedEvent(_remoteWork));

            VerifyDelete();
        }

        [Test]
        public void should_delete_if_the_grabbed_quality_is_the_higher()
        {
            GivenHeldRelease(new QualityModel(Quality.ScanLQ));

            InitializeReleases();
            Subject.Handle(new ChapterGrabbedEvent(_remoteWork));

            VerifyDelete();
        }

        [Test]
        public void should_not_delete_if_the_grabbed_quality_is_the_lower()
        {
            GivenHeldRelease(new QualityModel(Quality.HybridMQ));

            InitializeReleases();
            Subject.Handle(new ChapterGrabbedEvent(_remoteWork));

            VerifyNoDelete();
        }

        [Test]
        public void should_not_delete_other_chapter_part_of_the_grabbed_chapter()
        {
            _parsedWorkInfo.IsChapterPart = true;
            _parsedWorkInfo.ChapterPart = 2;
            GivenHeldRelease(_parsedWorkInfo.Quality);

            _remoteWork.ParsedWorkInfo = _parsedWorkInfo.JsonClone();
            _remoteWork.ParsedWorkInfo.ChapterPart = 1;

            InitializeReleases();
            Subject.Handle(new ChapterGrabbedEvent(_remoteWork));

            VerifyNoDelete();
        }

        private void VerifyDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }

        private void VerifyNoDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Never());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }
    }
}
