using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration;

[Migration(226)]
public class add_release_date_filtering_to_release_profiles : NzbDroneMigrationBase
{
    protected override void MainDbUpgrade()
    {
        Alter.Table("ReleaseProfiles").AddColumn("ReleaseDateRestriction").AsBoolean().WithDefaultValue(false);
        Alter.Table("ReleaseProfiles").AddColumn("ReleaseDateGracePeriod").AsInt32().WithDefaultValue(0);
    }
}
