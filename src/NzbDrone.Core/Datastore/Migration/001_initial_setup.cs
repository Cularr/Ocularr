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
                .WithColumn("Path").AsString().NotNullable().Unique();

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

            // QualityDefinitions
            Create.TableForModel("QualityDefinitions")
                .WithColumn("Quality").AsInt32().NotNullable().Unique()
                .WithColumn("Title").AsString().NotNullable().Unique();

            // QualityProfiles
            Create.TableForModel("QualityProfiles")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Cutoff").AsInt32().NotNullable()
                .WithColumn("Items").AsString().NotNullable()
                .WithColumn("UpgradeAllowed").AsInt32().Nullable()
                .WithColumn("FormatItems").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("MinFormatScore").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CutoffFormatScore").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("MinUpgradeFormatScore").AsInt32().NotNullable().WithDefaultValue(1);

            // DelayProfiles
            Create.TableForModel("DelayProfiles")
                .WithColumn("EnableUsenet").AsInt32().NotNullable()
                .WithColumn("EnableTorrent").AsInt32().NotNullable()
                .WithColumn("PreferredProtocol").AsInt32().NotNullable()
                .WithColumn("UsenetDelay").AsInt32().NotNullable()
                .WithColumn("TorrentDelay").AsInt32().NotNullable()
                .WithColumn("Order").AsInt32().NotNullable()
                .WithColumn("Tags").AsString().NotNullable()
                .WithColumn("BypassIfHighestQuality").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("BypassIfAboveCustomFormatScore").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("MinimumCustomFormatScore").AsInt32().Nullable();

            // ReleaseProfiles
            Create.TableForModel("ReleaseProfiles")
                .WithColumn("Required").AsString().Nullable()
                .WithColumn("Ignored").AsString().Nullable()
                .WithColumn("Tags").AsString().NotNullable()
                .WithColumn("Enabled").AsInt32().NotNullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("ExcludedTags").AsString().NotNullable()
                .WithColumn("IndexerIds").AsString().NotNullable()
                .WithColumn("ReleaseDateRestriction").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseDateGracePeriod").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AllowVolumePackWithoutAllChaptersReleased").AsInt32().NotNullable().WithDefaultValue(0);

            // CustomFormats
            Create.TableForModel("CustomFormats")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Specifications").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("IncludeCustomFormatWhenRenaming").AsInt32().NotNullable().WithDefaultValue(0);

            // AutoTagging
            Create.TableForModel("AutoTagging")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Specifications").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("RemoveTagsAutomatically").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Tags").AsString().NotNullable().WithDefaultValue("[]");

            // CustomFilters
            Create.TableForModel("CustomFilters")
                .WithColumn("Type").AsString().NotNullable()
                .WithColumn("Label").AsString().NotNullable()
                .WithColumn("Filters").AsString().NotNullable();

            // Series
            Create.TableForModel("Series")
                .WithColumn("BakaId").AsInt32().NotNullable().Unique()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("TitleSlug").AsString().Nullable()
                .WithColumn("CleanTitle").AsString().NotNullable()
                .WithColumn("Status").AsInt32().NotNullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("ReleaseSchedule").AsInt32().NotNullable()
                .WithColumn("Images").AsString().NotNullable()
                .WithColumn("Path").AsString().NotNullable()
                .WithColumn("Monitored").AsInt32().NotNullable()
                .WithColumn("VolumeFolder").AsInt32().NotNullable()
                .WithColumn("LastInfoSync").AsDateTime().Nullable()
                .WithColumn("PagesPerChapter").AsInt32().NotNullable()
                .WithColumn("Ordering").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Publishers").AsString().Nullable()
                .WithColumn("UseSceneNumbering").AsInt32().NotNullable()
                .WithColumn("FirstReleased").AsDateTime().Nullable()
                .WithColumn("Year").AsInt32().Nullable()
                .WithColumn("Volumes").AsString().Nullable()
                .WithColumn("Creators").AsString().Nullable()
                .WithColumn("Genres").AsString().Nullable()
                .WithColumn("Ratings").AsString().Nullable()
                .WithColumn("ContentRating").AsString().Nullable()
                .WithColumn("SortTitle").AsString().Nullable()
                .WithColumn("QualityProfileId").AsInt32().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("Added").AsDateTime().Nullable()
                .WithColumn("AddOptions").AsString().Nullable()
                .WithColumn("OriginalLanguage").AsInt32().NotNullable()
                .WithColumn("OriginalCountry").AsString().Nullable()
                .WithColumn("LastReleased").AsDateTime().Nullable()
                .WithColumn("MonitorNewItems").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SeriesType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SelectedCollectionId").AsInt32().Nullable();

            // Works
            Create.TableForModel("Works")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("ForeignWorkId").AsString().NotNullable()
                .WithColumn("Kind").AsInt32().NotNullable()
                .WithColumn("CountType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Number").AsDecimal(18, 6).Nullable()
                .WithColumn("NumberLabel").AsString().Nullable()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("ReleaseDate").AsString().Nullable()
                .WithColumn("ReleaseDateUtc").AsDateTime().Nullable()
                .WithColumn("PageCount").AsInt32().Nullable()
                .WithColumn("Images").AsString().NotNullable()
                .WithColumn("Monitored").AsBoolean().NotNullable()
                .WithColumn("FileState").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("LastSearchTime").AsDateTime().Nullable()
                .WithColumn("Added").AsDateTime().NotNullable();

            // WorkBindings
            Create.TableForModel("WorkBindings")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("ParentWorkId").AsInt32().NotNullable()
                .WithColumn("ChildWorkId").AsInt32().NotNullable();

            // WorkCollections
            Create.TableForModel("WorkCollections")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("ForeignCollectionId").AsString().Nullable()
                .WithColumn("Kind").AsInt32().NotNullable()
                .WithColumn("Language").AsString().Nullable()
                .WithColumn("Medium").AsString().Nullable()
                .WithColumn("Format").AsString().Nullable()
                .WithColumn("ForeignEditionId").AsString().Nullable()
                .WithColumn("EditionName").AsString().Nullable();

            // WorkCollectionMembers
            Create.TableForModel("WorkCollectionMembers")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("CollectionId").AsInt32().NotNullable()
                .WithColumn("WorkId").AsInt32().NotNullable()
                .WithColumn("Position").AsInt32().NotNullable();

            // Chapters
            Create.TableForModel("Chapters")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().NotNullable()
                .WithColumn("ChapterNumber").AsInt32().NotNullable()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("ChapterFileId").AsInt32().Nullable()
                .WithColumn("AbsoluteChapterNumber").AsInt32().Nullable()
                .WithColumn("SceneAbsoluteChapterNumber").AsInt32().Nullable()
                .WithColumn("SceneVolumeNumber").AsInt32().Nullable()
                .WithColumn("SceneChapterNumber").AsInt32().Nullable()
                .WithColumn("Monitored").AsInt32().Nullable()
                .WithColumn("ReleaseDateUtc").AsDateTime().Nullable()
                .WithColumn("ReleaseDate").AsString().Nullable()
                .WithColumn("Ratings").AsString().Nullable()
                .WithColumn("Images").AsString().Nullable()
                .WithColumn("UnverifiedSceneNumbering").AsInt32().NotNullable()
                .WithColumn("LastSearchTime").AsDateTime().Nullable()
                .WithColumn("BakaId").AsInt32().Nullable()
                .WithColumn("PageCount").AsInt32().NotNullable()
                .WithColumn("FinaleType").AsString().Nullable();

            // ChapterFiles
            Create.TableForModel("ChapterFiles")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Size").AsInt64().NotNullable()
                .WithColumn("DateAdded").AsDateTime().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().NotNullable()
                .WithColumn("SceneName").AsString().Nullable()
                .WithColumn("ReleaseGroup").AsString().Nullable()
                .WithColumn("MediaInfo").AsString().Nullable()
                .WithColumn("RelativePath").AsString().Nullable()
                .WithColumn("OriginalFilePath").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable()
                .WithColumn("IndexerFlags").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseHash").AsString().Nullable()
                .WithColumn("IsSplitPart").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SplitPart").AsInt32().Nullable()
                .WithColumn("SplitTotal").AsInt32().Nullable();

            // ChapterFileChapters
            Create.TableForModel("ChapterFileChapters")
                .WithColumn("ChapterFileId").AsInt32().NotNullable()
                .WithColumn("ChapterId").AsInt32().NotNullable();

            // WorkFiles
            Create.TableForModel("WorkFiles")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Size").AsInt64().NotNullable()
                .WithColumn("DateAdded").AsDateTime().NotNullable()
                .WithColumn("SceneName").AsString().Nullable()
                .WithColumn("ReleaseGroup").AsString().Nullable()
                .WithColumn("MediaInfo").AsString().Nullable()
                .WithColumn("RelativePath").AsString().Nullable()
                .WithColumn("OriginalFilePath").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable()
                .WithColumn("IndexerFlags").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ReleaseHash").AsString().Nullable()
                .WithColumn("IsSplitPart").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("SplitPart").AsInt32().Nullable()
                .WithColumn("SplitTotal").AsInt32().Nullable();

            // WorkFileWorks
            Create.TableForModel("WorkFileWorks")
                .WithColumn("WorkFileId").AsInt32().NotNullable()
                .WithColumn("WorkId").AsInt32().NotNullable();

            // ExternalLinks
            Create.TableForModel("ExternalLinks")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Url").AsString().NotNullable()
                .WithColumn("ExternalId").AsString().Nullable()
                .WithColumn("RelationshipType").AsInt32().NotNullable().WithDefaultValue(0);

            // History
            Create.TableForModel("History")
                .WithColumn("ChapterId").AsInt32().NotNullable()
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Date").AsDateTime().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Data").AsString().NotNullable()
                .WithColumn("EventType").AsInt32().Nullable()
                .WithColumn("DownloadId").AsString().Nullable()
                .WithColumn("Languages").AsString().NotNullable();

            // Blocklist
            Create.TableForModel("Blocklist")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("ChapterIds").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Quality").AsString().NotNullable()
                .WithColumn("Date").AsDateTime().NotNullable()
                .WithColumn("PublishedDate").AsDateTime().Nullable()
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
                .WithColumn("Added").AsDateTime().NotNullable()
                .WithColumn("ParsedWorkInfo").AsString().NotNullable()
                .WithColumn("Release").AsString().NotNullable()
                .WithColumn("Reason").AsInt32().NotNullable()
                .WithColumn("AdditionalInfo").AsString().Nullable();

            // RemotePathMappings
            Create.TableForModel("RemotePathMappings")
                .WithColumn("Host").AsString().NotNullable()
                .WithColumn("RemotePath").AsString().NotNullable()
                .WithColumn("LocalPath").AsString().NotNullable();

            // SceneMappings
            Create.TableForModel("SceneMappings")
                .WithColumn("BakaId").AsInt32().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().Nullable()
                .WithColumn("SearchTerm").AsString().NotNullable()
                .WithColumn("ParseTerm").AsString().NotNullable()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("ProviderName").AsString().Nullable()
                .WithColumn("TitleType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SceneVolumeNumber").AsInt32().Nullable()
                .WithColumn("FilterRegex").AsString().Nullable()
                .WithColumn("SearchMode").AsInt32().Nullable()
                .WithColumn("Comment").AsString().Nullable()
                .WithColumn("MappingId").AsString().Nullable();

            // NamingConfig
            Create.TableForModel("NamingConfig")
                .WithColumn("MultiChapterStyle").AsInt32().NotNullable()
                .WithColumn("RenameChapters").AsInt32().Nullable()
                .WithColumn("HierarchicalChapterFormat").AsString().Nullable()
                .WithColumn("ChronologicalChapterFormat").AsString().Nullable()
                .WithColumn("VolumeFolderFormat").AsString().Nullable()
                .WithColumn("SeriesFolderFormat").AsString().Nullable()
                .WithColumn("SequentialChapterFormat").AsString().Nullable()
                .WithColumn("ReplaceIllegalCharacters").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("SpecialsFolderFormat").AsString().Nullable()
                .WithColumn("ColonReplacementFormat").AsInt32().NotNullable().WithDefaultValue(4)
                .WithColumn("CustomColonReplacementFormat").AsString().NotNullable().WithDefaultValue("");

            // Indexers
            Create.TableForModel("Indexers")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("EnableRss").AsInt32().Nullable()
                .WithColumn("EnableAutomaticSearch").AsInt32().Nullable()
                .WithColumn("EnableInteractiveSearch").AsInt32().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(25)
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("DownloadClientId").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("VolumeSearchMaximumSingleChapterAge").AsInt32().NotNullable().WithDefaultValue(0);

            // IndexerStatus
            Create.TableForModel("IndexerStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTime().Nullable()
                .WithColumn("MostRecentFailure").AsDateTime().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTime().Nullable()
                .WithColumn("LastRssSyncReleaseInfo").AsString().Nullable();

            // DownloadClients
            Create.TableForModel("DownloadClients")
                .WithColumn("Enable").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().NotNullable()
                .WithColumn("ConfigContract").AsString().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("RemoveCompletedDownloads").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("RemoveFailedDownloads").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("Tags").AsString().Nullable();

            // DownloadClientStatus
            Create.TableForModel("DownloadClientStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTime().Nullable()
                .WithColumn("MostRecentFailure").AsDateTime().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTime().Nullable();

            // DownloadHistory
            Create.TableForModel("DownloadHistory")
                .WithColumn("EventType").AsInt32().NotNullable()
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("DownloadId").AsString().NotNullable()
                .WithColumn("SourceTitle").AsString().NotNullable()
                .WithColumn("Date").AsDateTime().NotNullable()
                .WithColumn("Protocol").AsInt32().Nullable()
                .WithColumn("IndexerId").AsInt32().Nullable()
                .WithColumn("DownloadClientId").AsInt32().Nullable()
                .WithColumn("Release").AsString().Nullable()
                .WithColumn("Data").AsString().Nullable();

            // Notifications
            Create.TableForModel("Notifications")
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("OnGrab").AsInt32().NotNullable()
                .WithColumn("OnDownload").AsInt32().NotNullable()
                .WithColumn("Settings").AsString().NotNullable()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("OnUpgrade").AsInt32().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("OnRename").AsInt32().NotNullable()
                .WithColumn("OnHealthIssue").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("IncludeHealthWarnings").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnSeriesDelete").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnChapterFileDelete").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnChapterFileDeleteForUpgrade").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("OnApplicationUpdate").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnManualInteractionRequired").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnSeriesAdd").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnHealthRestored").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnImportComplete").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("OnChapterRetag").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SupportsOnChapterRetag").AsInt32().NotNullable().WithDefaultValue(0);

            // NotificationStatus
            Create.TableForModel("NotificationStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTime().Nullable()
                .WithColumn("MostRecentFailure").AsDateTime().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTime().Nullable();

            // Metadata
            Create.TableForModel("Metadata")
                .WithColumn("Enable").AsInt32().NotNullable()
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
                .WithColumn("LastUpdated").AsDateTime().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().Nullable()
                .WithColumn("ChapterFileId").AsInt32().Nullable()
                .WithColumn("Hash").AsString().Nullable()
                .WithColumn("Added").AsDateTime().Nullable()
                .WithColumn("Extension").AsString().NotNullable();

            // ExtraFiles
            Create.TableForModel("ExtraFiles")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().NotNullable()
                .WithColumn("ChapterFileId").AsInt32().NotNullable()
                .WithColumn("RelativePath").AsString().NotNullable()
                .WithColumn("Extension").AsString().NotNullable()
                .WithColumn("Added").AsDateTime().NotNullable()
                .WithColumn("LastUpdated").AsDateTime().NotNullable();

            // ImportLists
            Create.TableForModel("ImportLists")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("EnableAutomaticAdd").AsInt32().Nullable()
                .WithColumn("RootFolderPath").AsString().NotNullable()
                .WithColumn("ShouldMonitor").AsInt32().NotNullable()
                .WithColumn("QualityProfileId").AsInt32().NotNullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("Ordering").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("VolumeFolder").AsInt32().NotNullable()
                .WithColumn("SearchForMissingChapters").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("TagExisting").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("MonitorNewItems").AsInt32().NotNullable().WithDefaultValue(0);

            // ImportListStatus
            Create.TableForModel("ImportListStatus")
                .WithColumn("ProviderId").AsInt32().NotNullable().Unique()
                .WithColumn("InitialFailure").AsDateTime().Nullable()
                .WithColumn("MostRecentFailure").AsDateTime().Nullable()
                .WithColumn("EscalationLevel").AsInt32().NotNullable()
                .WithColumn("DisabledTill").AsDateTime().Nullable()
                .WithColumn("LastInfoSync").AsDateTime().Nullable()
                .WithColumn("HasRemovedItemSinceLastClean").AsInt32().NotNullable().WithDefaultValue(0);

            // ImportListExclusions
            Create.TableForModel("ImportListExclusions")
                .WithColumn("BakaId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().NotNullable();

            // ImportListItems
            Create.TableForModel("ImportListItems")
                .WithColumn("ImportListId").AsInt32().NotNullable()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("BakaId").AsInt32().NotNullable()
                .WithColumn("Year").AsInt32().Nullable()
                .WithColumn("ReleaseDate").AsDateTime().Nullable();

            // Commands
            Create.TableForModel("Commands")
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Body").AsString().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable()
                .WithColumn("Status").AsInt32().NotNullable()
                .WithColumn("QueuedAt").AsDateTime().NotNullable()
                .WithColumn("StartedAt").AsDateTime().Nullable()
                .WithColumn("EndedAt").AsDateTime().Nullable()
                .WithColumn("Duration").AsString().Nullable()
                .WithColumn("Exception").AsString().Nullable()
                .WithColumn("Trigger").AsInt32().NotNullable()
                .WithColumn("Result").AsInt32().NotNullable();

            // ScheduledTasks
            Create.TableForModel("ScheduledTasks")
                .WithColumn("TypeName").AsString().NotNullable().Unique()
                .WithColumn("Interval").AsInt32().NotNullable()
                .WithColumn("LastExecution").AsDateTime().NotNullable()
                .WithColumn("LastStartTime").AsDateTime().Nullable();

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
                "CREATE INDEX \"IX_ChapterFiles_QualityId\" ON \"ChapterFiles\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_ChapterFiles_QualityId\" ON \"ChapterFiles\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_WorkFiles_QualityId\" ON \"WorkFiles\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_WorkFiles_QualityId\" ON \"WorkFiles\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (((\"Quality\"::jsonb ->> 'quality')::int));");
            Create.Index("IX_Blocklist_SeriesId").OnTable("Blocklist").OnColumn("SeriesId");

            Create.Index("IX_ChapterFileChapters_ChapterFileId").OnTable("ChapterFileChapters").OnColumn("ChapterFileId");
            Create.Index("IX_ChapterFileChapters_ChapterId").OnTable("ChapterFileChapters").OnColumn("ChapterId");
            Create.Index("IX_ChapterFileChapters_ChapterFileId_ChapterId").OnTable("ChapterFileChapters")
                .OnColumn("ChapterFileId").Ascending()
                .OnColumn("ChapterId").Ascending()
                .WithOptions().Unique();

            Create.Index("IX_ChapterFiles_SeriesId").OnTable("ChapterFiles").OnColumn("SeriesId");

            Create.Index("IX_Chapters_ChapterFileId").OnTable("Chapters").OnColumn("ChapterFileId");
            Create.Index("IX_Chapters_SeriesId").OnTable("Chapters").OnColumn("SeriesId");
            Create.Index("IX_Chapters_SeriesId_ReleaseDate").OnTable("Chapters")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("ReleaseDate").Ascending();
            Create.Index("IX_Chapters_SeriesId_VolumeNumber_ChapterNumber").OnTable("Chapters")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("VolumeNumber").Ascending()
                .OnColumn("ChapterNumber").Ascending();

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

            Create.Index("IX_History_ChapterId_Date").OnTable("History")
                .OnColumn("ChapterId").Ascending()
                .OnColumn("Date").Descending();
            Create.Index("IX_History_Date").OnTable("History").OnColumn("Date");
            Create.Index("IX_History_DownloadId_Date").OnTable("History")
                .OnColumn("DownloadId").Ascending()
                .OnColumn("Date").Descending();
            Create.Index("IX_History_EventType").OnTable("History").OnColumn("EventType");
            Create.Index("IX_History_SeriesId").OnTable("History").OnColumn("SeriesId");

            Create.Index("IX_ImportListExclusions_BakaId").OnTable("ImportListExclusions").OnColumn("BakaId").Unique();

            Create.Index("IX_Series_CleanTitle").OnTable("Series").OnColumn("CleanTitle");
            Create.Index("IX_Series_Path").OnTable("Series").OnColumn("Path");

            Create.Index("IX_ExternalLinks_SeriesId").OnTable("ExternalLinks").OnColumn("SeriesId");
            Create.Index("IX_ExternalLinks_Name_ExternalId").OnTable("ExternalLinks")
                .OnColumn("Name").Ascending()
                .OnColumn("ExternalId").Ascending();
        }

        protected override void LogDbUpgrade()
        {
            Create.TableForModel("Logs")
                .WithColumn("Message").AsString().NotNullable()
                .WithColumn("Time").AsDateTime().NotNullable().Indexed()
                .WithColumn("Logger").AsString().NotNullable()
                .WithColumn("Exception").AsString().Nullable()
                .WithColumn("ExceptionType").AsString().Nullable()
                .WithColumn("Level").AsString().NotNullable();
        }
    }
}
