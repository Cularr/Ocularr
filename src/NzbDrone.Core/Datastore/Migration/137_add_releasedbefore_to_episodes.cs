using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(137)]
    public class add_releasedbefore_to_episodes : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Episodes").AddColumn("ReleasedAfterVolumeNumber").AsInt32().Nullable()
                                   .AddColumn("ReleasedBeforeVolumeNumber").AsInt32().Nullable()
                                   .AddColumn("ReleasedBeforeEpisodeNumber").AsInt32().Nullable();
        }
    }
}
