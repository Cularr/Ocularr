using System.Data;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class setup_notificationsFixture : MigrationTest<SetupNotifications>
    {
        private static readonly string[] Tables =
        {
            "AlternativeTitles", "AutoTagging", "Blocklist", "Commands", "Config", "CustomFilters", "CustomFormats", "DelayProfiles",
            "DownloadClientStatus", "DownloadClients", "DownloadHistory", "ExtraFiles", "History", "ImportListExclusions", "ImportListItems",
            "ImportListStatus", "ImportLists", "IndexerStatus", "Indexers", "Metadata", "MetadataFiles", "NamingConfig", "NotificationStatus",
            "Notifications", "OidcLogouts", "PendingReleases", "PluginSources", "Plugins", "QualityDefinitions", "QualityProfileQualityRanks",
            "QualityProfiles", "ReleaseProfiles", "RemotePathMappings", "RootFolders", "ScheduledTasks", "Series", "SeriesExternalLinks",
            "SeriesTranslations", "SourceCredits", "Tags", "Users", "WorkBindings", "WorkCollectionMembers", "WorkCollections",
            "WorkExternalLinks", "WorkFileWorks", "WorkFiles", "WorkLinks", "Works"
        };

        private static IDataReader SelectNoRows(IDbConnection db, string table)
        {
            return db.ExecuteReader($"SELECT * FROM \"{table}\" WHERE 1 = 0");
        }

        private static string[] GetColumns(IDbConnection db, string table)
        {
            using var reader = SelectNoRows(db, table);

            return Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
        }

        [Test]
        public void should_create_all_tables()
        {
            using var db = WithDapperMigrationTestDb();

            Tables.Should().HaveCount(49);
            Tables.Should().AllSatisfy(t => GetColumns(db, t).Should().Contain("Id"));
        }

        [Test]
        public void should_add_default_delay_profile_with_protocol_items()
        {
            using var db = WithDapperMigrationTestDb();

            var items = db.Query<string>("SELECT \"Items\" FROM \"DelayProfiles\"").ToList();

            items.Should().Equal("[{\"protocol\":\"usenet\",\"allowed\":true,\"delay\":0},{\"protocol\":\"torrent\",\"allowed\":true,\"delay\":0}]");
        }

        [Test]
        public void should_keep_series_data_on_work_links()
        {
            using var db = WithDapperMigrationTestDb();

            GetColumns(db, "Works").Should().NotContain(new[] { "SeriesId", "Monitored", "VolumeNumber", "AbsoluteNumber", "InEdition", "LastSearchTime", "Added" });
            GetColumns(db, "WorkLinks").Should().Contain(new[] { "SeriesId", "WorkId", "Monitored", "VolumeNumber", "AbsoluteNumber", "InEdition", "InMonitoredEdition", "LastSearchTime", "Added" });
        }

        [TestCase("Blocklist")]
        [TestCase("DownloadHistory")]
        public void should_store_protocol_as_text(string table)
        {
            using var db = WithDapperMigrationTestDb();
            using var reader = SelectNoRows(db, table);

            reader.GetDataTypeName(reader.GetOrdinal("Protocol")).Should().BeEquivalentTo("TEXT");
        }
    }
}
