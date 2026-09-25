using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(9)]
    public class fix_rename_chapters : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Delete.Column("VolumeFolderFormat").FromTable("NamingConfig");

            IfDatabase("sqlite").Update.Table("NamingConfig").Set(new { RenameChapters = 1 }).Where(new { RenameChapters = -1 });
            IfDatabase("sqlite").Update.Table("NamingConfig").Set(new { RenameChapters = 0 }).Where(new { RenameChapters = -2 });
        }
    }
}
