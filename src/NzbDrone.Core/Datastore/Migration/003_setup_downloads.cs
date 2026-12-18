using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(3)]
    public class SetupDownloads : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Indexers
            Create.TableForModel("Indexers")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("EnableRss").AsBoolean().Nullable()
                .WithColumn("EnableAutomaticSearch").AsBoolean().Nullable()
                .WithColumn("EnableInteractiveSearch").AsBoolean().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(25)
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("DownloadClientId").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("VolumeSearchMaximumSingleChapterAge").AsInt32().NotNullable().WithDefaultValue(0);

            // IndexerStatus
            Create.TableForModel("IndexerStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable()
                .WithColumn("LastRssSyncReleaseInfo").AsString().Nullable();

            // DownloadClients
            Create.TableForModel("DownloadClients")
                .WithColumn("Enable").AsBoolean().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().NotNullable()
                .WithColumn("ConfigContract").AsString().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("RemoveCompletedDownloads").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("RemoveFailedDownloads").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("Tags").AsString().Nullable();

            // DownloadClientStatus
            Create.TableForModel("DownloadClientStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable();

            // RemotePathMappings
            Create.TableForModel("RemotePathMappings")
                .WithColumn("Host").AsString().NotNullable()
                .WithColumn("RemotePath").AsString().NotNullable()
                .WithColumn("LocalPath").AsString().NotNullable();

            // PluginSources
            Create.TableForModel("PluginSources")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("Tags").AsString().Nullable();

            // Plugins
            Create.TableForModel("Plugins")
                .WithColumn("Owner").AsString().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Implementation").AsString().Nullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("SourceId").AsInt32().Nullable()
                .WithColumn("AutoUpdate").AsBoolean().NotNullable().WithDefaultValue(false);

            // Blocklist
            Create.TableForModel("Blocklist")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("WorkIds").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("PublishedDate").AsDateTimeOffset().Nullable()
                .WithColumn("Size").AsInt64().Nullable()
                .WithColumn("Protocol").AsString().Nullable()
                .WithColumn("Indexer").AsString().Nullable()
                .WithColumn("Message").AsString().Nullable()
                .WithColumn("TorrentInfoHash").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable()
                .WithColumn("IndexerFlags").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Source").AsString().Nullable();

            // PendingReleases
            Create.TableForModel("PendingReleases")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("Added").AsDateTimeOffset().NotNullable()
                .WithColumn("ParsedWorkInfo").AsString().NotNullable()
                .WithColumn("Release").AsString().NotNullable()
                .WithColumn("Reason").AsInt32().NotNullable()
                .WithColumn("AdditionalInfo").AsString().Nullable();

            // DownloadHistory
            Create.TableForModel("DownloadHistory")
                .WithColumn("EventType").AsInt32().NotNullable()
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("DownloadId").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("Protocol").AsString().Nullable()
                .WithColumn("IndexerId").AsInt32().Nullable()
                .WithColumn("DownloadClientId").AsInt32().Nullable()
                .WithColumn("Release").AsString().Nullable()
                .WithColumn("Data").AsString().Nullable();

            // History
            Create.TableForModel("History")
                .WithColumn("WorkId").AsInt32().NotNullable()
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Data").AsString().NotNullable()
                .WithColumn("EventType").AsInt32().Nullable()
                .WithColumn("DownloadId").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable();

            Create.Index().OnTable("Plugins")
                .OnColumn("Owner").Ascending()
                .OnColumn("Name").Ascending()
                .WithOptions().Unique();

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (((\"Quality\"::jsonb ->> 'quality')::int));");
            Create.Index("IX_Blocklist_SeriesId").OnTable("Blocklist").OnColumn("SeriesId");

            Create.Index("IX_DownloadHistory_DownloadId").OnTable("DownloadHistory").OnColumn("DownloadId");
            Create.Index("IX_DownloadHistory_EventType").OnTable("DownloadHistory").OnColumn("EventType");
            Create.Index("IX_DownloadHistory_SeriesId").OnTable("DownloadHistory").OnColumn("SeriesId");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_History_QualityId\" ON \"History\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_History_QualityId\" ON \"History\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            Create.Index("IX_History_WorkId_Date").OnTable("History")
                .OnColumn("WorkId").Ascending()
                .OnColumn("Date").Descending();
            Create.Index("IX_History_Date").OnTable("History").OnColumn("Date");
            Create.Index("IX_History_DownloadId_Date").OnTable("History")
                .OnColumn("DownloadId").Ascending()
                .OnColumn("Date").Descending();
            Create.Index("IX_History_EventType").OnTable("History").OnColumn("EventType");
            Create.Index("IX_History_SeriesId").OnTable("History").OnColumn("SeriesId");
        }
    }
}
