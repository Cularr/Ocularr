using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(1)]
    public class InitialSetup : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Config
            Create.TableForModel("Config")
                .WithColumn("Key").AsString().NotNullable().Unique()
                .WithColumn("Value").AsString().NotNullable();

            // RootFolders
            Create.TableForModel("RootFolders")
                .WithColumn("Path").AsString().NotNullable().Unique()
                .WithColumn("DefaultQualityProfileId").AsInt32().WithDefaultValue(0)
                .WithColumn("DefaultEditionProfileId").AsInt32().WithDefaultValue(0)
                .WithColumn("DefaultMonitorOption").AsInt32().WithDefaultValue(0)
                .WithColumn("DefaultNewItemMonitorOption").AsInt32().WithDefaultValue(0)
                .WithColumn("DefaultTags").AsString().WithDefaultValue("[]");

            // Tags
            Create.TableForModel("Tags")
                .WithColumn("Label").AsString().NotNullable().Unique();

            // Users
            Create.TableForModel("Users")
                .WithColumn("Identifier").AsString().NotNullable().Unique()
                .WithColumn("Username").AsString().NotNullable().Unique()
                .WithColumn("Password").AsString().NotNullable()
                .WithColumn("Salt").AsString().Nullable()
                .WithColumn("Iterations").AsInt32().Nullable();

            // OidcLogouts
            Create.TableForModel("OidcLogouts")
                .WithColumn("SessionId").AsString().Nullable()
                .WithColumn("Subject").AsString().Nullable()
                .WithColumn("Timestamp").AsDateTimeOffset();

            // QualityDefinitions
            Create.TableForModel("QualityDefinitions")
                .WithColumn("Quality").AsInt32().NotNullable().Unique()
                .WithColumn("Title").AsString().NotNullable().Unique();

            // QualityProfiles
            Create.TableForModel("QualityProfiles")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Cutoff").AsInt32().NotNullable()
                .WithColumn("Items").AsString().NotNullable()
                .WithColumn("UpgradeAllowed").AsBoolean().Nullable()
                .WithColumn("PartialUpgradeAllowed").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("FormatItems").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("MinFormatScore").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CutoffFormatScore").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("MinUpgradeFormatScore").AsInt32().NotNullable().WithDefaultValue(1);

            // QualityProfileQualityRanks
            Create.TableForModel("QualityProfileQualityRanks")
                .WithColumn("ProfileId").AsInt32().NotNullable()
                .WithColumn("QualityId").AsInt32().NotNullable()
                .WithColumn("Score").AsDouble().NotNullable();

            // EditionProfiles
            Create.TableForModel("EditionProfiles")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Items").AsString().NotNullable();

            // DelayProfiles
            Create.TableForModel("DelayProfiles")
                .WithColumn("Order").AsInt32().NotNullable()
                .WithColumn("Tags").AsString().NotNullable()
                .WithColumn("BypassIfHighestQuality").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("BypassIfAboveCustomFormatScore").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("MinimumCustomFormatScore").AsInt32().Nullable()
                .WithColumn("Items").AsString().NotNullable().WithDefaultValue("[]");

            Insert.IntoTable("DelayProfiles").Row(new
            {
                Order = int.MaxValue,
                Tags = "[]",
                Items = "[{\"protocol\":\"usenet\",\"allowed\":true,\"delay\":0},{\"protocol\":\"torrent\",\"allowed\":true,\"delay\":0}]"
            });

            // ReleaseProfiles
            Create.TableForModel("ReleaseProfiles")
                .WithColumn("Required").AsString().Nullable()
                .WithColumn("Ignored").AsString().Nullable()
                .WithColumn("Tags").AsString().NotNullable()
                .WithColumn("Enabled").AsBoolean().NotNullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("ExcludedTags").AsString().NotNullable()
                .WithColumn("IndexerIds").AsString().NotNullable()
                .WithColumn("ReleaseDateRestriction").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("ReleaseDateGracePeriod").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AllowVolumePackWithoutAllChaptersReleased").AsBoolean().NotNullable().WithDefaultValue(false);

            // CustomFormats
            Create.TableForModel("CustomFormats")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Specifications").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("IncludeCustomFormatWhenRenaming").AsBoolean().NotNullable().WithDefaultValue(false);

            // AutoTagging
            Create.TableForModel("AutoTagging")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Specifications").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("RemoveTagsAutomatically").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("Tags").AsString().NotNullable().WithDefaultValue("[]");

            // CustomFilters
            Create.TableForModel("CustomFilters")
                .WithColumn("Type").AsString().NotNullable()
                .WithColumn("Label").AsString().NotNullable()
                .WithColumn("Filters").AsString().NotNullable();

            // NamingConfig
            Create.TableForModel("NamingConfig")
                .WithColumn("MultiChapterStyle").AsInt32().NotNullable()
                .WithColumn("RenameChapters").AsBoolean().Nullable()
                .WithColumn("HierarchicalChapterFormat").AsString().Nullable()
                .WithColumn("ChronologicalChapterFormat").AsString().Nullable()
                .WithColumn("VolumeFolderFormat").AsString().Nullable()
                .WithColumn("EditionFolderFormat").AsString().Nullable()
                .WithColumn("SeriesFolderFormat").AsString().Nullable()
                .WithColumn("SequentialChapterFormat").AsString().Nullable()
                .WithColumn("ReplaceIllegalCharacters").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("SpecialsFolderFormat").AsString().Nullable()
                .WithColumn("ColonReplacementFormat").AsInt32().NotNullable().WithDefaultValue(4)
                .WithColumn("CustomColonReplacementFormat").AsString().NotNullable().WithDefaultValue("");

            // Commands
            Create.TableForModel("Commands")
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Body").AsString().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable()
                .WithColumn("Status").AsInt32().NotNullable()
                .WithColumn("QueuedAt").AsDateTimeOffset().NotNullable()
                .WithColumn("StartedAt").AsDateTimeOffset().Nullable()
                .WithColumn("EndedAt").AsDateTimeOffset().Nullable()
                .WithColumn("Duration").AsString().Nullable()
                .WithColumn("Exception").AsString().Nullable()
                .WithColumn("Trigger").AsInt32().NotNullable()
                .WithColumn("Result").AsInt32().NotNullable();

            // ScheduledTasks
            Create.TableForModel("ScheduledTasks")
                .WithColumn("TypeName").AsString().NotNullable().Unique()
                .WithColumn("Interval").AsInt32().NotNullable()
                .WithColumn("LastExecution").AsDateTimeOffset().NotNullable()
                .WithColumn("LastStartTime").AsDateTimeOffset().Nullable();

            // SourceCredits
            Create.TableForModel("SourceCredits")
                .WithColumn("Code").AsString().NotNullable().Unique()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("Text").AsString().Nullable()
                .WithColumn("Icon").AsString().Nullable();

            Create.Index().OnTable("QualityProfileQualityRanks")
                .OnColumn("ProfileId").Ascending()
                .OnColumn("QualityId").Ascending()
                .WithOptions().Unique();

            Alter.Table("VersionInfo").AlterColumn("AppliedOn").AsDateTimeOffset().Nullable();
        }

        protected override void LogDbUpgrade()
        {
            Create.TableForModel("Logs")
                .WithColumn("Message").AsString().NotNullable()
                .WithColumn("Time").AsDateTimeOffset().NotNullable().Indexed()
                .WithColumn("Logger").AsString().NotNullable()
                .WithColumn("Exception").AsString().Nullable()
                .WithColumn("ExceptionType").AsString().Nullable()
                .WithColumn("Level").AsString().NotNullable();

            Create.TableForModel("UpdateHistory")
                .WithColumn("Date").AsDateTimeOffset().NotNullable().Indexed()
                .WithColumn("Version").AsString().NotNullable()
                .WithColumn("EventType").AsInt32().NotNullable();

            Alter.Table("VersionInfo").AlterColumn("AppliedOn").AsDateTimeOffset().Nullable();
        }
    }
}
