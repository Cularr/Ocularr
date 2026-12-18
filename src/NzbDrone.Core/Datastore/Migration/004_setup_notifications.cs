using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(4)]
    public class SetupNotifications : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Notifications
            Create.TableForModel("Notifications")
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("OnGrab").AsBoolean().NotNullable()
                .WithColumn("OnDownload").AsBoolean().NotNullable()
                .WithColumn("Settings").AsString().NotNullable()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("OnUpgrade").AsBoolean().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("OnRename").AsBoolean().NotNullable()
                .WithColumn("OnHealthIssue").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("IncludeHealthWarnings").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnSeriesDelete").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnWorkFileDelete").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnWorkFileDeleteForUpgrade").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("OnApplicationUpdate").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnManualInteractionRequired").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnSeriesAdd").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnHealthRestored").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnImportComplete").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("OnChapterRetag").AsBoolean().NotNullable().WithDefaultValue(false);

            // NotificationStatus
            Create.TableForModel("NotificationStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable();

            // Metadata
            Create.TableForModel("Metadata")
                .WithColumn("Enable").AsBoolean().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().NotNullable()
                .WithColumn("ConfigContract").AsString().NotNullable();

            // MetadataFiles
            Create.TableForModel("MetadataFiles")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Consumer").AsString().NotNullable()
                .WithColumn("Type").AsInt32().NotNullable()
                .WithColumn("RelativePath").AsString().NotNullable()
                .WithColumn("LastUpdated").AsDateTimeOffset().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().Nullable()
                .WithColumn("WorkFileId").AsInt32().Nullable()
                .WithColumn("Hash").AsString().Nullable()
                .WithColumn("Added").AsDateTimeOffset().Nullable()
                .WithColumn("Extension").AsString().NotNullable();

            // ExtraFiles
            Create.TableForModel("ExtraFiles")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().NotNullable()
                .WithColumn("WorkFileId").AsInt32().NotNullable()
                .WithColumn("RelativePath").AsString().NotNullable()
                .WithColumn("Extension").AsString().NotNullable()
                .WithColumn("Added").AsDateTimeOffset().NotNullable()
                .WithColumn("LastUpdated").AsDateTimeOffset().NotNullable();

            // ImportLists
            Create.TableForModel("ImportLists")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("EnableAutomaticAdd").AsBoolean().Nullable()
                .WithColumn("RootFolderPath").AsString().NotNullable()
                .WithColumn("ShouldMonitor").AsInt32().NotNullable()
                .WithColumn("QualityProfileId").AsInt32().NotNullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("Ordering").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("VolumeFolder").AsBoolean().NotNullable()
                .WithColumn("SearchForMissingChapters").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("TagExisting").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("MonitorNewItems").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Language").AsInt32().Nullable().WithDefaultValue(1);

            // ImportListStatus
            Create.TableForModel("ImportListStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTimeOffset().Nullable()
                .WithColumn("MostRecentFailure").AsDateTimeOffset().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTimeOffset().Nullable()
                .WithColumn("LastInfoSync").AsDateTimeOffset().Nullable()
                .WithColumn("HasRemovedItemSinceLastClean").AsBoolean().NotNullable().WithDefaultValue(false);

            // ImportListExclusions
            Create.TableForModel("ImportListExclusions")
                .WithColumn("ForeignSeriesId").AsString().NotNullable()
                .WithColumn("Title").AsString().NotNullable();

            // ImportListItems
            Create.TableForModel("ImportListItems")
                .WithColumn("ImportListId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("ForeignSeriesId").AsString().NotNullable()
                .WithColumn("Year").AsInt32().Nullable()
                .WithColumn("ReleaseDate").AsDateTimeOffset().Nullable()
                .WithColumn("ExternalLinks").AsString().NotNullable().WithDefaultValue("[]");

            Create.Index("IX_ImportListExclusions_ForeignSeriesId").OnTable("ImportListExclusions").OnColumn("ForeignSeriesId").Unique();
        }
    }
}
