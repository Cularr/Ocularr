using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class PendingReleaseServiceFixture : CoreTest<PendingReleaseService>
    {
        private void GivenPendingRelease()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                              .Setup(v => v.All())
                              .Returns(new List<PendingRelease>
                                {
                                      new PendingRelease { Release = new ReleaseInfo { IndexerId = 1 } }
                                });
        }

        [Test]
        public void should_not_ignore_pending_items_from_available_indexer()
        {
            Mocker.GetMock<IIndexerStatusService>()
                .Setup(v => v.GetBlockedProviders())
                .Returns(new List<IndexerStatus>());

            GivenPendingRelease();

            var results = Subject.GetPending();

            results.Should().NotBeEmpty();
            Mocker.GetMock<IMakeDownloadDecision>()
                  .Verify(v => v.GetRssDecision(It.Is<List<ReleaseInfo>>(d => d.Count == 0), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_ignore_pending_items_from_unavailable_indexer()
        {
            Mocker.GetMock<IIndexerStatusService>()
                .Setup(v => v.GetBlockedProviders())
                .Returns(new List<IndexerStatus> { new IndexerStatus { ProviderId = 1, DisabledTill = DateTime.UtcNow.AddHours(2) } });

            GivenPendingRelease();

            var results = Subject.GetPending();

            results.Should().BeEmpty();
        }

        [Test]
        public void should_list_volume_works_of_pending_release()
        {
            var series = new Series { Id = 1, Title = "Series Title", SeriesType = SeriesType.Manga, QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() }, Tags = new HashSet<int>() };
            var chapter = new Work { Id = 5, Kind = WorkKind.Chapter, Number = 5 };
            var seriesWorks = new SeriesWorks();
            var parsedWorkInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", ChapterNumbers = [5], Quality = new QualityModel(Quality.Unknown) };

            seriesWorks.Works.AddRange(new[] { chapter, new Work { Id = 40, Kind = WorkKind.Volume } });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = 40, ChildWorkId = chapter.Id });

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(v => v.All())
                  .Returns(new List<PendingRelease>
                    {
                        new PendingRelease { Id = 1, SeriesId = series.Id, Title = "Series Title 005", ParsedWorkInfo = parsedWorkInfo, Release = new ReleaseInfo { Title = "Series Title 005", PublishDate = DateTime.UtcNow } }
                    });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Series> { series });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(parsedWorkInfo, series))
                  .Returns(new RemoteWork { Series = series, ParsedWorkInfo = parsedWorkInfo, Works = new List<Work> { chapter }, SeriesWorks = seriesWorks });

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.AllForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new List<DelayProfile> { new DelayProfile() });

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile());

            Subject.Handle(new ApplicationStartedEvent());

            Subject.GetPendingQueue().Single().VolumeWorkIds.Should().Equal(40);
        }
    }
}
