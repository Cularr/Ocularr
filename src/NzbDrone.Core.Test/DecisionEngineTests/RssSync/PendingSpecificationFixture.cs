using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class PendingSpecificationFixture : CoreTest<PendingSpecification>
    {
        private readonly ReleaseDecisionInformation _information = new(false, null);

        private Series _series;
        private Work _chapter;
        private RemoteWork _remoteWork;

        private Series _otherSeries;
        private Work _otherChapter;

        private ReleaseInfo _releaseInfo;

        [SetUp]
        public void Setup()
        {
            CustomFormatsTestHelpers.GivenCustomFormats();

            _series = Builder<Series>.CreateNew()
                                     .With(e => e.QualityProfile = new QualityProfile
                                                                {
                                                                    UpgradeAllowed = true,
                                                                    Items = Qualities.QualityFixture.GetDefaultQualities(),
                                                                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(),
                                                                    MinFormatScore = 0
                                                                })
                                     .Build();

            _chapter = Builder<Work>.CreateNew()
                                    .With(e => e.SeriesId = _series.Id)
                                    .Build();

            _otherSeries = Builder<Series>.CreateNew()
                                          .With(s => s.Id = 2)
                                          .Build();

            _otherChapter = Builder<Work>.CreateNew()
                                            .With(e => e.SeriesId = _otherSeries.Id)
                                            .With(e => e.Id = 2)
                                            .With(e => e.VolumeNumber = 2)
                                            .With(e => e.Number = 2)
                                            .Build();

            _releaseInfo = Builder<ReleaseInfo>.CreateNew()
                                               .Build();

            _remoteWork = Builder<RemoteWork>.CreateNew()
                                             .With(r => r.Series = _series)
                                             .With(r => r.Works = new List<Work> { _chapter })
                                             .With(r => r.ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.Spanish } })
                                             .With(r => r.CustomFormats = new List<CustomFormat>())
                                             .Build();

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteWork>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSharedSeriesWorks(It.IsAny<RemoteWork>()))
                  .Returns(new SeriesWorks());
        }

        private void GivenEmptyPendingQueue()
        {
            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>());
        }

        private void GivenPendingQueue(IEnumerable<RemoteWork> remoteWorks)
        {
            var queue = remoteWorks.Select(remoteWork => new Queue.Queue
            {
                RemoteWork = remoteWork
            });

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(queue.ToList());
        }

        [Test]
        public void should_return_true_when_pending_queue_is_empty()
        {
            GivenEmptyPendingQueue();

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }

        [Test]
        public void should_return_true_when_not_pushed_release()
        {
            _remoteWork.ReleaseSource = ReleaseSourceType.Rss;

            GivenEmptyPendingQueue();

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Never);
        }

        [Test]
        public void should_return_true_when_series_and_chapter_is_not_pending()
        {
            GivenEmptyPendingQueue();

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>
                {
                    new()
                    {
                        RemoteWork = new RemoteWork
                        {
                            Series = _otherSeries,
                            Works = new List<Work> { _otherChapter }
                        }
                    }
                });

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }

        [Test]
        public void should_return_true_when_chapter_is_not_pending()
        {
            GivenEmptyPendingQueue();

            _otherChapter.SeriesId = _series.Id;

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>
                {
                    new()
                    {
                        RemoteWork = new RemoteWork
                        {
                            Series = _series,
                            Works = new List<Work> { _otherChapter }
                        }
                    }
                });

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeTrue();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }

        [Test]
        public void should_return_false_when_chapter_is_pending()
        {
            GivenEmptyPendingQueue();

            Mocker.GetMock<IPendingReleaseService>()
                .Setup(s => s.GetPendingQueue())
                .Returns(new List<Queue.Queue>
                {
                    new()
                    {
                        RemoteWork = new RemoteWork
                        {
                            Series = _series,
                            Works = new List<Work> { _chapter }
                        }
                    }
                });

            Subject.IsSatisfiedBy(_remoteWork, _information).Accepted.Should().BeFalse();

            Mocker.GetMock<IPendingReleaseService>()
                .Verify(s => s.GetPendingQueue(), Times.Once);
        }
    }
}
