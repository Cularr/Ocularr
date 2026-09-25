using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(56)]
    public class add_mediainfo_to_chapterfile : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("ChapterFiles").AddColumn("MediaInfo").AsString().Nullable();
        }
    }
}
