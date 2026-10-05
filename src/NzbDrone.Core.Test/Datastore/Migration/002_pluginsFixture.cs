using System;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class pluginsFixture : MigrationTest<AddPlugins>
    {
        private static void GivenBlocklist(AddPlugins c, int id, int? protocol)
        {
            c.Insert.IntoTable("Blocklist").Row(new
            {
                SeriesId = 1,
                ChapterIds = "[1]",
                SourceTitle = $"Release {id}",
                Quality = "{\"quality\": 1}",
                Date = DateTime.UtcNow,
                Protocol = protocol,
                Languages = "[]"
            });
        }

        [Test]
        public void should_move_delay_profiles_to_protocol_items()
        {
            using var db = WithDapperMigrationTestDb(c =>
            {
                c.Insert.IntoTable("DelayProfiles").Row(new
                {
                    EnableUsenet = false,
                    EnableTorrent = true,
                    PreferredProtocol = 2,
                    UsenetDelay = 30,
                    TorrentDelay = 60,
                    Order = 1,
                    Tags = "[1]"
                });
            });

            var items = db.Query<string>("SELECT \"Items\" FROM \"DelayProfiles\" ORDER BY \"Id\"").ToList();

            items.Should().HaveCount(2);
            items[0].Should().Be("[{\"protocol\":\"usenet\",\"allowed\":true,\"delay\":0},{\"protocol\":\"torrent\",\"allowed\":true,\"delay\":0}]");
            items[1].Should().Be("[{\"protocol\":\"torrent\",\"allowed\":true,\"delay\":60},{\"protocol\":\"usenet\",\"allowed\":false,\"delay\":30}]");
        }

        [Test]
        public void should_convert_protocol_numbers_to_names()
        {
            using var db = WithDapperMigrationTestDb(c =>
            {
                GivenBlocklist(c, 1, 1);
                GivenBlocklist(c, 2, 2);
                GivenBlocklist(c, 3, 0);
                GivenBlocklist(c, 4, null);

                c.Insert.IntoTable("DownloadHistory").Row(new { EventType = 1, SeriesId = 1, DownloadId = "a", SourceTitle = "A", Date = DateTime.UtcNow, Protocol = 2 });
            });

            db.Query<(string, string)>("SELECT \"SourceTitle\", \"Protocol\" FROM \"Blocklist\" ORDER BY \"SourceTitle\"")
                .Should().Equal(("Release 1", "usenet"), ("Release 2", "torrent"), ("Release 3", "unknown"), ("Release 4", null));

            db.Query<string>("SELECT \"Protocol\" FROM \"DownloadHistory\"").Should().Equal("torrent");
        }

        [Test]
        public void should_keep_blocklist_quality_index()
        {
            using var db = WithDapperMigrationTestDb();

            var sql = db.GetType().Name.StartsWith("SQLite", StringComparison.OrdinalIgnoreCase)
                ? "SELECT sql FROM sqlite_master WHERE type = 'index' AND name = 'IX_Blocklist_QualityId'"
                : "SELECT indexdef FROM pg_indexes WHERE indexname = 'IX_Blocklist_QualityId'";

            db.Query<string>(sql).Single().Should().Contain("quality");
        }
    }
}
