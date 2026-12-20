using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class GetPendingQueueFixture : CoreTest<PendingReleaseService>
    {
        private List<PendingRelease> _pending;
        private Series _series;
        private List<Work> _chapters;
        private CustomFormat _customFormat;

        [SetUp]
        public void Setup()
        {
            _pending = new List<PendingRelease>();

            _customFormat = new CustomFormat("Preferred") { Id = 1 };

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Id = 1)
                                     .With(s => s.QualityProfile = new QualityProfile
                                     {
                                         Items = Qualities.QualityFixture.GetDefaultQualities(),
                                         FormatItems = new List<ProfileFormatItem>
                                         {
                                             new() { Format = _customFormat, Score = 100 }
                                         }
                                     })
                                     .Build();

            _chapters = Builder<Work>.CreateListOfSize(2)
                                     .All()
                                     .With(e => e.SeriesId = _series.Id)
                                     .With(e => e.VolumeNumber = 1)
                                     .Build()
                                     .ToList();

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_pending);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Series> { _series });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>()))
                  .Returns<ParsedWorkInfo, Series>((p, _) => new RemoteWork
                  {
                      Works = _chapters.Where(e => p.ChapterNumbers.Contains(e.Number.Value)).ToList()
                  });

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteWork>(), It.IsAny<long>()))
                  .Returns<RemoteWork, long>((r, _) => r.Release.Title.Contains("Preferred")
                      ? new List<CustomFormat> { _customFormat }
                      : new List<CustomFormat>());

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.AllForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new List<DelayProfile> { new() { TorrentDelay = 60, PreferredProtocol = DownloadProtocol.Torrent } });

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile { TorrentDelay = 60, PreferredProtocol = DownloadProtocol.Torrent });

            Mocker.GetMock<ITaskManager>()
                  .Setup(s => s.GetNextExecution(It.IsAny<Type>()))
                  .Returns(DateTime.UtcNow.AddMinutes(15));
        }

        private void AddPending(int id, string title, decimal[] chapters, Quality quality, PendingReleaseReason reason = PendingReleaseReason.Delay)
        {
            _pending.Add(new PendingRelease
            {
                Id = id,
                SeriesId = _series.Id,
                Title = title,
                Reason = reason,
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    SeriesTitle = _series.Title,
                    VolumeNumbers = [1],
                    ChapterNumbers = chapters,
                    Quality = new QualityModel(quality)
                },
                Release = new ReleaseInfo
                {
                    Title = title,
                    DownloadProtocol = DownloadProtocol.Torrent,
                    PublishDate = DateTime.UtcNow
                }
            });
        }

        private List<Queue.Queue> GetPendingQueue()
        {
            Subject.Handle(new ApplicationStartedEvent());

            return Subject.GetPendingQueue();
        }

        [Test]
        public void should_return_one_item_for_multiple_pending_releases_of_the_same_chapter()
        {
            AddPending(1, "Series Title v01 c001 (Digital) (Group1)", [1], Quality.DigitalMQ);
            AddPending(2, "Series Title v01 c001 (Digital) (Group2)", [1], Quality.DigitalMQ);
            AddPending(3, "Series Title v01 c001 (Digital) (Group3)", [1], Quality.DigitalMQ);

            GetPendingQueue().Should().HaveCount(1);
        }

        [Test]
        public void should_return_highest_quality_release_for_chapter()
        {
            AddPending(1, "Series Title v01 c001 (Digital) (Group)", [1], Quality.DigitalMQ);
            AddPending(2, "Series Title v01 c001 (Digital HQ) (Group)", [1], Quality.DigitalHQ);

            GetPendingQueue().Should().ContainSingle()
                .Which.Title.Should().Be("Series Title v01 c001 (Digital HQ) (Group)");
        }

        [Test]
        public void should_return_highest_custom_format_score_release_when_quality_is_equal()
        {
            AddPending(1, "Series Title v01 c001 (Digital) (Group)", [1], Quality.DigitalMQ);
            AddPending(2, "Series Title v01 c001 (Digital) (Preferred)", [1], Quality.DigitalMQ);
            AddPending(3, "Series Title v01 c001 (Digital) (Other)", [1], Quality.DigitalMQ);

            GetPendingQueue().Should().ContainSingle()
                .Which.Title.Should().Be("Series Title v01 c001 (Digital) (Preferred)");
        }

        [Test]
        public void should_return_one_item_per_chapter_group()
        {
            AddPending(1, "Series Title v01 c001 (Digital) (Group)", [1], Quality.DigitalMQ);
            AddPending(2, "Series Title v01 c001 (Digital) (Other)", [1], Quality.DigitalMQ);
            AddPending(3, "Series Title v01 c001-002 (Digital) (Group)", [1, 2], Quality.DigitalMQ);
            AddPending(4, "Series Title v01 c001-002 (Digital) (Other)", [1, 2], Quality.DigitalMQ);

            GetPendingQueue().Should().HaveCount(2);
        }

        [Test]
        public void should_not_return_fallback_releases()
        {
            AddPending(1, "Series Title v01 c001 (Digital) (Group)", [1], Quality.DigitalMQ, PendingReleaseReason.Fallback);

            GetPendingQueue().Should().BeEmpty();
        }
    }
}
