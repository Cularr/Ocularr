using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SharedWorkQueueSpecificationFixture : CoreTest
    {
        private Series _series;
        private Series _magazine;
        private RemoteWork _subject;

        [SetUp]
        public void Setup()
        {
            CustomFormatsTestHelpers.GivenCustomFormats();
            Mocker.Resolve<UpgradableSpecification>();

            var profile = new QualityProfile
            {
                UpgradeAllowed = true,
                Cutoff = Quality.HybridHQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(),
                MinFormatScore = 0
            };

            _series = new Series { Id = 1, QualityProfile = profile };
            _magazine = new Series { Id = 2, QualityProfile = profile, SeriesType = SeriesType.Magazine };

            var chapter = new Work { Id = 823, SeriesId = 1, Kind = WorkKind.Chapter };

            _subject = new RemoteWork
            {
                Series = _series,
                Works = new List<Work> { chapter },
                Release = new ReleaseInfo(),
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } },
                CustomFormats = new List<CustomFormat>()
            };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSharedSeriesWorks(It.Is<RemoteWork>(r => r.Series.Id == 1)))
                  .Returns(new SeriesWorks { Works = new List<Work> { chapter } });

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteWork>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteWork>(), It.IsAny<long>(), It.IsAny<Series>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile());
        }

        private RemoteWork Queued(Series series, int workId, Quality quality)
        {
            return new RemoteWork
            {
                Series = series,
                Works = new List<Work> { new Work { Id = workId, SeriesId = series.Id, Kind = WorkKind.Chapter } },
                Release = new ReleaseInfo { Title = "queued" },
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(quality), Languages = new List<Language> { Language.English } }
            };
        }

        private void GivenQueue(RemoteWork remoteWork)
        {
            Mocker.GetMock<IQueueService>()
                  .Setup(s => s.GetQueue())
                  .Returns(new List<Queue.Queue> { new Queue.Queue { RemoteWork = remoteWork, TrackedDownloadState = TrackedDownloadState.Downloading } });
        }

        [Test]
        public void should_reject_when_another_series_already_downloads_the_work()
        {
            GivenQueue(Queued(_magazine, 823, Quality.RetailLQ));

            Mocker.Resolve<QueueSpecification>().IsSatisfiedBy(_subject, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_use_shared_works_of_the_release()
        {
            Mocker.GetMock<IWorkLinkRepository>().Setup(s => s.GetSharingSeriesIds(1)).Returns(new List<int>());
            Mocker.GetMock<IWorkRepository>().Setup(s => s.GetBySeriesId(1)).Returns(new List<Work>());
            Mocker.SetConstant<ISharedWorkNeighbourhood>(Mocker.Resolve<SharedWorkNeighbourhood>());
            Mocker.SetConstant<IWorkService>(Mocker.Resolve<WorkService>());
            _subject.SharedSeriesWorks = new SeriesWorks { Works = new List<Work> { _subject.Works[0] } };
            GivenQueue(Queued(_magazine, 823, Quality.RetailLQ));

            Mocker.Resolve<QueueSpecification>().IsSatisfiedBy(_subject, new()).Accepted.Should().BeFalse();

            Mocker.GetMock<IWorkLinkRepository>().Verify(v => v.GetSharingSeriesIds(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_load_shared_works_once_for_all_release_checks()
        {
            Mocker.GetMock<IWorkLinkRepository>().Setup(s => s.GetSharingSeriesIds(1)).Returns(new List<int> { 1 });
            Mocker.GetMock<IWorkRepository>().Setup(s => s.GetBySeriesId(1)).Returns(new List<Work> { _subject.Works[0] });
            Mocker.GetMock<IWorkBindingRepository>().Setup(s => s.GetBySeriesId(1)).Returns(new List<WorkBinding>());
            Mocker.GetMock<IWorkBindingRepository>().Setup(s => s.GetByChildWorkIds(It.IsAny<List<int>>())).Returns(new List<WorkBinding>());
            Mocker.GetMock<IWorkBindingRepository>().Setup(s => s.GetByParentWorkIds(It.IsAny<List<int>>())).Returns(new List<WorkBinding>());
            Mocker.GetMock<NzbDrone.Core.Configuration.IConfigService>().SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedChapters).Returns(true);
            Mocker.GetMock<NzbDrone.Core.Profiles.Releases.IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<NzbDrone.Core.Profiles.Releases.ReleaseProfile>());
            Mocker.SetConstant<ISharedWorkNeighbourhood>(Mocker.Resolve<SharedWorkNeighbourhood>());
            Mocker.SetConstant<IWorkService>(Mocker.Resolve<WorkService>());

            _subject.Works[0].FileState = WorkFileState.Direct;
            _subject.Works[0].WorkFiles = new List<NzbDrone.Core.MediaFiles.WorkFile>();
            _subject.ParsedWorkInfo.FullVolume = true;
            _series.QualityProfile.Value.PartialUpgradeAllowed = false;

            Mocker.Resolve<FullVolumeSpecification>().IsSatisfiedBy(_subject, new());
            Mocker.Resolve<SameChaptersGrabSpecification>().IsSatisfiedBy(_subject, new());
            Mocker.Resolve<DeletedWorkFileSpecification>().IsSatisfiedBy(_subject, new() { SearchCriteria = null });
            Mocker.Resolve<UpgradeDiskSpecification>().IsSatisfiedBy(_subject, new());

            Mocker.GetMock<IWorkRepository>().Verify(v => v.GetBySeriesId(1), Times.Once());
        }

        [Test]
        public void should_accept_when_the_download_of_another_series_is_worse()
        {
            GivenQueue(Queued(_magazine, 823, Quality.ScanLQ));

            Mocker.Resolve<QueueSpecification>().IsSatisfiedBy(_subject, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_another_series_downloads_a_different_work()
        {
            GivenQueue(Queued(_magazine, 900, Quality.RetailLQ));

            Mocker.Resolve<QueueSpecification>().IsSatisfiedBy(_subject, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_delay_pushed_release_when_another_series_has_the_work_pending()
        {
            _subject.ReleaseSource = ReleaseSourceType.ReleasePush;

            Mocker.GetMock<IPendingReleaseService>()
                  .Setup(s => s.GetPendingQueue())
                  .Returns(new List<Queue.Queue> { new Queue.Queue { RemoteWork = Queued(_magazine, 823, Quality.RetailLQ) } });

            Mocker.Resolve<PendingSpecification>().IsSatisfiedBy(_subject, new() { SearchCriteria = null }).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_a_chapter_part_from_another_source_queued_for_another_series()
        {
            var queued = Queued(_magazine, 823, Quality.RetailLQ);
            queued.ParsedWorkInfo.IsChapterPart = true;
            queued.ParsedWorkInfo.ChapterPart = 1;
            queued.ParsedWorkInfo.ChapterPartTotal = 2;
            GivenQueue(queued);

            _subject.ParsedWorkInfo.IsChapterPart = true;
            _subject.ParsedWorkInfo.ChapterPart = 2;
            _subject.ParsedWorkInfo.ChapterPartTotal = 3;

            Mocker.Resolve<QueueSpecification>().IsSatisfiedBy(_subject, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_score_a_queued_release_of_another_series_for_the_subject_series()
        {
            GivenQueue(Queued(_magazine, 823, Quality.ScanLQ));

            Mocker.Resolve<QueueSpecification>().IsSatisfiedBy(_subject, new());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Verify(x => x.ParseCustomFormat(It.IsAny<RemoteWork>(), It.IsAny<long>(), It.Is<Series>(s => s.Id == _series.Id)), Times.Once());
        }

        [Test]
        public void should_delay_pushed_chapter_when_another_series_has_its_volume_pending()
        {
            _subject.ReleaseSource = ReleaseSourceType.ReleasePush;
            var volume = Queued(_magazine, 50, Quality.RetailLQ);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSharedSeriesWorks(It.Is<RemoteWork>(r => r.Series.Id == 1)))
                  .Returns(new SeriesWorks
                  {
                      Works = new List<Work> { _subject.Works[0], volume.Works[0] },
                      Bindings = new List<WorkBinding> { new() { ParentWorkId = 50, ChildWorkId = 823 } }
                  });

            Mocker.GetMock<IPendingReleaseService>()
                  .Setup(s => s.GetPendingQueue())
                  .Returns(new List<Queue.Queue> { new Queue.Queue { RemoteWork = volume } });

            Mocker.Resolve<PendingSpecification>().IsSatisfiedBy(_subject, new() { SearchCriteria = null }).Accepted.Should().BeFalse();
        }
    }
}
