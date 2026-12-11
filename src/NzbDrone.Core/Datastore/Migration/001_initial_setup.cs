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

            // DelayProfiles
            Create.TableForModel("DelayProfiles")
                .WithColumn("EnableUsenet").AsBoolean().NotNullable()
                .WithColumn("EnableTorrent").AsBoolean().NotNullable()
                .WithColumn("PreferredProtocol").AsInt32().NotNullable()
                .WithColumn("UsenetDelay").AsInt32().NotNullable()
                .WithColumn("TorrentDelay").AsInt32().NotNullable()
                .WithColumn("Order").AsInt32().NotNullable()
                .WithColumn("Tags").AsString().NotNullable()
                .WithColumn("BypassIfHighestQuality").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("BypassIfAboveCustomFormatScore").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("MinimumCustomFormatScore").AsInt32().Nullable();

            Insert.IntoTable("DelayProfiles").Row(new
            {
                EnableUsenet = true,
                EnableTorrent = true,
                PreferredProtocol = 1,
                UsenetDelay = 0,
                TorrentDelay = 0,
                Order = int.MaxValue,
                Tags = "[]"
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

            // Series
            Create.TableForModel("Series")
                .WithColumn("ForeignSeriesId").AsString().NotNullable().Unique()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("TitleSlug").AsString().Nullable().Indexed()
                .WithColumn("CleanTitle").AsString().NotNullable()
                .WithColumn("Status").AsInt32().NotNullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("ReleaseSchedule").AsInt32().NotNullable()
                .WithColumn("Images").AsString().NotNullable()
                .WithColumn("Path").AsString().NotNullable()
                .WithColumn("PendingPath").AsString().Nullable()
                .WithColumn("VolumeFolder").AsBoolean().NotNullable()
                .WithColumn("EditionFolder").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("LastInfoSync").AsDateTimeOffset().Nullable()
                .WithColumn("PagesPerChapter").AsInt32().NotNullable()
                .WithColumn("Ordering").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Publishers").AsString().Nullable()
                .WithColumn("ChapterTerm").AsString().Nullable()
                .WithColumn("FirstReleased").AsDateTimeOffset().Nullable()
                .WithColumn("Year").AsInt32().Nullable()
                .WithColumn("Creators").AsString().Nullable()
                .WithColumn("Genres").AsString().Nullable()
                .WithColumn("Ratings").AsString().Nullable()
                .WithColumn("ContentRating").AsString().Nullable()
                .WithColumn("SortTitle").AsString().Nullable()
                .WithColumn("QualityProfileId").AsInt32().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("Added").AsDateTimeOffset().Nullable()
                .WithColumn("AddOptions").AsString().Nullable()
                .WithColumn("OriginalLanguage").AsInt32().NotNullable()
                .WithColumn("OriginalCountry").AsString().Nullable()
                .WithColumn("LastReleased").AsDateTimeOffset().Nullable()
                .WithColumn("MonitorNewItems").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SeriesType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SelectedCollectionId").AsInt32().Nullable()
                .WithColumn("Language").AsInt32().Nullable().WithDefaultValue(1)
                .WithColumn("OriginalTitle").AsString().Nullable()
                .WithColumn("CleanOriginalTitle").AsString().Nullable()
                .WithColumn("MainTitle").AsString().Nullable()
                .WithColumn("MainOverview").AsString().Nullable();

            // Works
            Create.TableForModel("Works")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("ForeignWorkId").AsString().NotNullable()
                .WithColumn("ForeignSeriesId").AsString().Nullable()
                .WithColumn("Kind").AsInt32().NotNullable()
                .WithColumn("CountType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Number").AsDecimal(18, 6).Nullable()
                .WithColumn("NumberLabel").AsString().Nullable()
                .WithColumn("VolumeNumber").AsInt32().Nullable()
                .WithColumn("AbsoluteNumber").AsInt32().Nullable()
                .WithColumn("InEdition").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("MainTitle").AsString().Nullable()
                .WithColumn("Titles").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("ReleaseDate").AsString().Nullable()
                .WithColumn("ReleaseDateUtc").AsDateTimeOffset().Nullable()
                .WithColumn("PageCount").AsInt32().Nullable()
                .WithColumn("Isbn").AsString().Nullable()
                .WithColumn("Images").AsString().NotNullable()
                .WithColumn("Monitored").AsBoolean().NotNullable()
                .WithColumn("FileState").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("LastSearchTime").AsDateTimeOffset().Nullable()
                .WithColumn("Added").AsDateTimeOffset().NotNullable();

            // WorkBindings
            Create.TableForModel("WorkBindings")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("ParentWorkId").AsInt32().NotNullable()
                .WithColumn("ChildWorkId").AsInt32().NotNullable()
                .WithColumn("Position").AsInt32().Nullable();

            // WorkCollections
            Create.TableForModel("WorkCollections")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("ForeignCollectionId").AsString().Nullable()
                .WithColumn("Kind").AsInt32().NotNullable()
                .WithColumn("Language").AsString().Nullable()
                .WithColumn("Medium").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ForeignEditionId").AsString().Nullable()
                .WithColumn("EditionName").AsString().Nullable();

            // WorkCollectionMembers
            Create.TableForModel("WorkCollectionMembers")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("CollectionId").AsInt32().NotNullable()
                .WithColumn("WorkId").AsInt32().NotNullable()
                .WithColumn("Position").AsInt32().NotNullable();

            // WorkFiles
            Create.TableForModel("WorkFiles")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().Nullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Size").AsInt64().NotNullable()
                .WithColumn("DateAdded").AsDateTimeOffset().NotNullable()
                .WithColumn("SceneName").AsString().Nullable()
                .WithColumn("ReleaseGroup").AsString().Nullable()
                .WithColumn("MediaInfo").AsString().Nullable()
                .WithColumn("RelativePath").AsString().Nullable()
                .WithColumn("OriginalFilePath").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable()
                .WithColumn("LanguageDetected").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("IndexerFlags").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseHash").AsString().Nullable()
                .WithColumn("IsChapterPart").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("ChapterPart").AsInt32().Nullable()
                .WithColumn("ChapterPartTotal").AsInt32().Nullable()
                .WithColumn("IsDamaged").AsBoolean().NotNullable().WithDefaultValue(false);

            // WorkFileWorks
            Create.TableForModel("WorkFileWorks")
                .WithColumn("WorkFileId").AsInt32().NotNullable()
                .WithColumn("WorkId").AsInt32().NotNullable();

            // SeriesExternalLinks
            Create.TableForModel("SeriesExternalLinks")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Url").AsString().Nullable()
                .WithColumn("ExternalId").AsString().Nullable()
                .WithColumn("RelationshipType").AsInt32().NotNullable().WithDefaultValue(0);

            // WorkExternalLinks
            Create.TableForModel("WorkExternalLinks")
                .WithColumn("WorkId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Url").AsString().Nullable()
                .WithColumn("ExternalId").AsString().Nullable()
                .WithColumn("RelationshipType").AsInt32().NotNullable().WithDefaultValue(0);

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

            // Blocklist
            Create.TableForModel("Blocklist")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("WorkIds").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("PublishedDate").AsDateTimeOffset().Nullable()
                .WithColumn("Size").AsInt64().Nullable()
                .WithColumn("Protocol").AsInt32().Nullable()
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

            // RemotePathMappings
            Create.TableForModel("RemotePathMappings")
                .WithColumn("Host").AsString().NotNullable()
                .WithColumn("RemotePath").AsString().NotNullable()
                .WithColumn("LocalPath").AsString().NotNullable();

            // AlternativeTitles
            Create.TableForModel("AlternativeTitles")
                .WithColumn("SeriesId").AsInt32().NotNullable().Indexed()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("CleanTitle").AsString().NotNullable().Indexed()
                .WithColumn("TitleType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Language").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Comment").AsString().Nullable();

            Create.TableForModel("SeriesTranslations")
                .WithColumn("SeriesId").AsInt32().Indexed()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("CleanTitle").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("Language").AsInt32();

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

            // DownloadHistory
            Create.TableForModel("DownloadHistory")
                .WithColumn("EventType").AsInt32().NotNullable()
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("DownloadId").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Date").AsDateTimeOffset().NotNullable()
                .WithColumn("Protocol").AsInt32().Nullable()
                .WithColumn("IndexerId").AsInt32().Nullable()
                .WithColumn("DownloadClientId").AsInt32().Nullable()
                .WithColumn("Release").AsString().Nullable()
                .WithColumn("Data").AsString().Nullable();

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

            // QualityProfileQualityRanks
            Create.TableForModel("QualityProfileQualityRanks")
                .WithColumn("ProfileId").AsInt32().NotNullable()
                .WithColumn("QualityId").AsInt32().NotNullable()
                .WithColumn("Score").AsDouble().NotNullable();

            // Indexes
            Create.Index().OnTable("QualityProfileQualityRanks")
                .OnColumn("ProfileId").Ascending()
                .OnColumn("QualityId").Ascending()
                .WithOptions().Unique();

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_History_QualityId\" ON \"History\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_History_QualityId\" ON \"History\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_WorkFiles_QualityId\" ON \"WorkFiles\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_WorkFiles_QualityId\" ON \"WorkFiles\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (((\"Quality\"::jsonb ->> 'quality')::int));");
            Create.Index("IX_Blocklist_SeriesId").OnTable("Blocklist").OnColumn("SeriesId");

            Create.Index("IX_WorkFiles_SeriesId_RelativePath").OnTable("WorkFiles").OnColumn("SeriesId").Ascending().OnColumn("RelativePath").Ascending();

            Create.Index("IX_WorkFileWorks_WorkId").OnTable("WorkFileWorks").OnColumn("WorkId");
            Create.Index("IX_WorkFileWorks_WorkFileId_WorkId").OnTable("WorkFileWorks")
                .OnColumn("WorkFileId").Ascending()
                .OnColumn("WorkId").Ascending()
                .WithOptions().Unique();

            Create.Index("IX_Works_SeriesId_ForeignWorkId").OnTable("Works")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("ForeignWorkId").Ascending()
                .WithOptions().Unique();
            Create.Index("IX_Works_Isbn").OnTable("Works").OnColumn("Isbn");

            Create.Index("IX_WorkBindings_SeriesId").OnTable("WorkBindings").OnColumn("SeriesId");
            Create.Index("IX_WorkBindings_ChildWorkId").OnTable("WorkBindings").OnColumn("ChildWorkId");
            Create.Index("IX_WorkBindings_ParentWorkId_ChildWorkId").OnTable("WorkBindings")
                .OnColumn("ParentWorkId").Ascending()
                .OnColumn("ChildWorkId").Ascending()
                .WithOptions().Unique();

            Create.Index("IX_WorkCollections_SeriesId").OnTable("WorkCollections").OnColumn("SeriesId");

            Create.Index("IX_WorkCollectionMembers_SeriesId").OnTable("WorkCollectionMembers").OnColumn("SeriesId");
            Create.Index("IX_WorkCollectionMembers_WorkId").OnTable("WorkCollectionMembers").OnColumn("WorkId");
            Create.Index("IX_WorkCollectionMembers_CollectionId_WorkId").OnTable("WorkCollectionMembers")
                .OnColumn("CollectionId").Ascending()
                .OnColumn("WorkId").Ascending()
                .WithOptions().Unique();

            Create.Index("IX_DownloadHistory_DownloadId").OnTable("DownloadHistory").OnColumn("DownloadId");
            Create.Index("IX_DownloadHistory_EventType").OnTable("DownloadHistory").OnColumn("EventType");
            Create.Index("IX_DownloadHistory_SeriesId").OnTable("DownloadHistory").OnColumn("SeriesId");

            Create.Index("IX_History_WorkId_Date").OnTable("History")
                .OnColumn("WorkId").Ascending()
                .OnColumn("Date").Descending();
            Create.Index("IX_History_Date").OnTable("History").OnColumn("Date");
            Create.Index("IX_History_DownloadId_Date").OnTable("History")
                .OnColumn("DownloadId").Ascending()
                .OnColumn("Date").Descending();
            Create.Index("IX_History_EventType").OnTable("History").OnColumn("EventType");
            Create.Index("IX_History_SeriesId").OnTable("History").OnColumn("SeriesId");

            Create.Index("IX_ImportListExclusions_ForeignSeriesId").OnTable("ImportListExclusions").OnColumn("ForeignSeriesId").Unique();

            Create.Index("IX_Series_CleanTitle").OnTable("Series").OnColumn("CleanTitle");
            Create.Index("IX_Series_CleanOriginalTitle").OnTable("Series").OnColumn("CleanOriginalTitle");
            Create.Index("IX_Series_Path").OnTable("Series").OnColumn("Path");

            Create.Index("IX_SeriesExternalLinks_SeriesId").OnTable("SeriesExternalLinks").OnColumn("SeriesId");
            Create.Index("IX_SeriesExternalLinks_Name_ExternalId").OnTable("SeriesExternalLinks")
                .OnColumn("Name").Ascending()
                .OnColumn("ExternalId").Ascending();
            Create.Index("IX_WorkExternalLinks_WorkId").OnTable("WorkExternalLinks").OnColumn("WorkId");
            Create.Index("IX_WorkExternalLinks_ExternalId").OnTable("WorkExternalLinks").OnColumn("ExternalId");
            Create.Index("IX_WorkExternalLinks_Url").OnTable("WorkExternalLinks").OnColumn("Url");

            Create.TableForModel("SourceCredits")
                .WithColumn("Code").AsString().NotNullable().Unique()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("Text").AsString().Nullable()
                .WithColumn("Icon").AsString().Nullable();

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
