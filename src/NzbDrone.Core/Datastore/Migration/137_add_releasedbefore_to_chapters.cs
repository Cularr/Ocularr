using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(137)]
    public class add_releasedbefore_to_chapters : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Chapters").AddColumn("ReleasedAfterVolumeNumber").AsInt32().Nullable()
                                   .AddColumn("ReleasedBeforeVolumeNumber").AsInt32().Nullable()
                                   .AddColumn("ReleasedBeforeChapterNumber").AsInt32().Nullable();
        }
    }
}
