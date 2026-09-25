using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(95)]
    public class add_additional_chapters_index : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.Index().OnTable("Chapters").OnColumn("SeriesId").Ascending()
                                              .OnColumn("VolumeNumber").Ascending()
                                              .OnColumn("ChapterNumber").Ascending();
        }
    }
}
