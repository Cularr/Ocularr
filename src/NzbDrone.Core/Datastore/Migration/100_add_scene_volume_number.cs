using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(100)]
    public class add_scene_volume_number : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("SceneMappings").AlterColumn("VolumeNumber").AsInt32().Nullable();
            Alter.Table("SceneMappings").AddColumn("SceneVolumeNumber").AsInt32().Nullable();
        }
    }
}
