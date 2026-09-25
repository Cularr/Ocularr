using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(137)]
    public class add_airedbefore_to_episodes : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Episodes").AddColumn("AiredAfterVolumeNumber").AsInt32().Nullable()
                                   .AddColumn("AiredBeforeVolumeNumber").AsInt32().Nullable()
                                   .AddColumn("AiredBeforeEpisodeNumber").AsInt32().Nullable();
        }
    }
}
