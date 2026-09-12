using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.IndexerTests.Protocols;

namespace NzbDrone.Core.Test.Datastore
{
    [TestFixture]
    public class DownloadProtocolDatabaseFixture : DbTest<DownloadHistoryRepository, DownloadHistory>
    {
        private static readonly DownloadProtocol[] Protocols = { DownloadProtocol.Usenet, DownloadProtocol.Torrent, SuwayomiTestProtocol.Suwayomi };

        [SetUp]
        public void Setup()
        {
            foreach (var protocol in Protocols)
            {
                Subject.Insert(new DownloadHistory
                {
                    EventType = DownloadHistoryEventType.DownloadGrabbed,
                    SeriesId = 1,
                    DownloadId = protocol.Id,
                    SourceTitle = $"Release {protocol}",
                    Date = DateTime.UtcNow,
                    Protocol = protocol
                });
            }
        }

        [Test]
        public void should_round_trip_plugin_protocols()
        {
            Subject.All().Select(h => h.Protocol).Should().BeEquivalentTo(Protocols);
        }

        [Test]
        public void should_filter_by_protocols_case_insensitively()
        {
            var history = Expression.Parameter(typeof(DownloadHistory), "h");
            var protocol = Expression.Property(history, nameof(DownloadHistory.Protocol));
            var body = Expression.OrElse(
                Expression.Equal(protocol, Expression.Constant(new DownloadProtocol("SUWAYOMI"))),
                Expression.Equal(protocol, Expression.Constant(new DownloadProtocol("Torrent"))));

            var spec = new PagingSpec<DownloadHistory>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "date",
                SortDirection = SortDirection.Descending,
                FilterExpressions = new List<Expression<Func<DownloadHistory, bool>>> { Expression.Lambda<Func<DownloadHistory, bool>>(body, history) }
            };

            Subject.GetPaged(spec).Records.Select(h => h.Protocol).Should().BeEquivalentTo(new[] { DownloadProtocol.Torrent, SuwayomiTestProtocol.Suwayomi });
        }

        [Test]
        public void should_round_trip_blocklist_protocols()
        {
            var repository = Mocker.Resolve<BlocklistRepository>();

            repository.Insert(new Blocklist
            {
                SeriesId = 1,
                ChapterIds = new List<int> { 1 },
                SourceTitle = "Release",
                Quality = new QualityModel(Quality.ScanMQ),
                Languages = new List<Language>(),
                Date = DateTime.UtcNow,
                Protocol = SuwayomiTestProtocol.Suwayomi
            });

            repository.All().Single().Protocol.Should().Be(SuwayomiTestProtocol.Suwayomi);
        }
    }
}
