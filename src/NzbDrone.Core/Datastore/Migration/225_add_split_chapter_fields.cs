using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(225)]
    public class add_split_chapter_fields : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("ChapterFiles")
                .AddColumn("IsSplitPart").AsBoolean().WithDefaultValue(false)
                .AddColumn("SplitPart").AsInt32().Nullable()
                .AddColumn("SplitTotal").AsInt32().Nullable();

            Create.TableForModel("ChapterFileChapters")
                .WithColumn("ChapterFileId").AsInt32().NotNullable().Indexed()
                .WithColumn("ChapterId").AsInt32().NotNullable().Indexed();

            Create.Index("IX_ChapterFileChapters_ChapterFileId_ChapterId")
                .OnTable("ChapterFileChapters")
                .OnColumn("ChapterFileId").Ascending()
                .OnColumn("ChapterId").Ascending()
                .WithOptions().Unique();
        }
    }
}
