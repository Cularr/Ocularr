using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(45)]
    public class add_indexes : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.Index().OnTable("Blacklist").OnColumn("SeriesId");

            Create.Index().OnTable("ChapterFiles").OnColumn("SeriesId");

            Create.Index().OnTable("Chapters").OnColumn("ChapterFileId");
            Create.Index().OnTable("Chapters").OnColumn("SeriesId");

            Create.Index().OnTable("History").OnColumn("ChapterId");
            Create.Index().OnTable("History").OnColumn("Date");

            Create.Index().OnTable("Series").OnColumn("Path");
            Create.Index().OnTable("Series").OnColumn("CleanTitle");
            Create.Index().OnTable("Series").OnColumn("TvRageId");
        }
    }
}
