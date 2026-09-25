using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(172)]
    public class add_VolumeSearchMaximumSingleChapterAge_to_indexers : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Indexers").AddColumn("VolumeSearchMaximumSingleChapterAge").AsInt32().NotNullable().WithDefaultValue(0);
        }
    }
}
