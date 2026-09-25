using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration;

[Migration(232)]
public class add_volume_pack_release_date_to_release_profiles : NzbDroneMigrationBase
{
    protected override void MainDbUpgrade()
    {
        Alter.Table("ReleaseProfiles").AddColumn("AllowVolumePackWithoutAllChaptersReleased").AsBoolean().WithDefaultValue(false);
    }
}
