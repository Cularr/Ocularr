using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(2)]
    public class SetupLibrary : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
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
                .WithColumn("EditionProfileId").AsInt32().NotNullable().WithDefaultValue(0)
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
                .WithColumn("ForeignWorkId").AsString().NotNullable()
                .WithColumn("ForeignSeriesId").AsString().Nullable()
                .WithColumn("Kind").AsInt32().NotNullable()
                .WithColumn("CountType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Number").AsDecimal(18, 6).Nullable()
                .WithColumn("NumberLabel").AsString().Nullable()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("MainTitle").AsString().Nullable()
                .WithColumn("Titles").AsString().NotNullable().WithDefaultValue("[]")
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("ReleaseDate").AsString().Nullable()
                .WithColumn("ReleaseDateUtc").AsDateTimeOffset().Nullable()
                .WithColumn("PageCount").AsInt32().Nullable()
                .WithColumn("Isbn").AsString().Nullable()
                .WithColumn("Images").AsString().NotNullable()
                .WithColumn("FileState").AsInt32().NotNullable().WithDefaultValue(0);

            // WorkLinks
            Create.TableForModel("WorkLinks")
                .WithColumn("SeriesId").AsInt32().NotNullable()
                .WithColumn("WorkId").AsInt32().NotNullable()
                .WithColumn("Monitored").AsBoolean().NotNullable()
                .WithColumn("VolumeNumber").AsInt32().Nullable()
                .WithColumn("AbsoluteNumber").AsInt32().Nullable()
                .WithColumn("InEdition").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("InMonitoredEdition").AsBoolean().NotNullable().WithDefaultValue(true)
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
                .WithColumn("EditionName").AsString().Nullable()
                .WithColumn("Monitored").AsBoolean().NotNullable().WithDefaultValue(false);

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

            // AlternativeTitles
            Create.TableForModel("AlternativeTitles")
                .WithColumn("SeriesId").AsInt32().NotNullable().Indexed()
                .WithColumn("Title").AsString().NotNullable()
                .WithColumn("CleanTitle").AsString().NotNullable().Indexed()
                .WithColumn("TitleType").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Language").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Comment").AsString().Nullable();

            // SeriesTranslations
            Create.TableForModel("SeriesTranslations")
                .WithColumn("SeriesId").AsInt32().Indexed()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("CleanTitle").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("Language").AsInt32();

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_WorkFiles_QualityId\" ON \"WorkFiles\" (json_extract(\"Quality\", '$.quality'));");
            IfDatabase(ProcessorIdConstants.PostgreSQL).Execute.Sql(
                "CREATE INDEX \"IX_WorkFiles_QualityId\" ON \"WorkFiles\" (((\"Quality\"::jsonb ->> 'quality')::int));");

            Create.Index("IX_WorkFiles_SeriesId_RelativePath").OnTable("WorkFiles").OnColumn("SeriesId").Ascending().OnColumn("RelativePath").Ascending();

            Create.Index("IX_WorkFileWorks_WorkId").OnTable("WorkFileWorks").OnColumn("WorkId");
            Create.Index("IX_WorkFileWorks_WorkFileId_WorkId").OnTable("WorkFileWorks")
                .OnColumn("WorkFileId").Ascending()
                .OnColumn("WorkId").Ascending()
                .WithOptions().Unique();

            Create.Index("IX_Works_ForeignWorkId").OnTable("Works").OnColumn("ForeignWorkId").Unique();
            Create.Index("IX_Works_Isbn").OnTable("Works").OnColumn("Isbn");

            Create.Index("IX_WorkLinks_SeriesId_WorkId").OnTable("WorkLinks")
                .OnColumn("SeriesId").Ascending()
                .OnColumn("WorkId").Ascending()
                .WithOptions().Unique();
            Create.Index("IX_WorkLinks_WorkId").OnTable("WorkLinks").OnColumn("WorkId");

            Create.Index("IX_WorkBindings_SeriesId").OnTable("WorkBindings").OnColumn("SeriesId");
            Create.Index("IX_WorkBindings_ParentWorkId").OnTable("WorkBindings").OnColumn("ParentWorkId");
            Create.Index("IX_WorkBindings_ChildWorkId").OnTable("WorkBindings").OnColumn("ChildWorkId");
            Create.Index("IX_WorkBindings_SeriesId_ParentWorkId_ChildWorkId").OnTable("WorkBindings")
                .OnColumn("SeriesId").Ascending()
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
        }
    }
}
