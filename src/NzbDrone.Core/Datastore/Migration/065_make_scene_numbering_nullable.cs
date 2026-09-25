using System;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(65)]
    public class make_scene_numbering_nullable : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Update.Table("Chapters").Set(new { AbsoluteChapterNumber = DBNull.Value }).Where(new { AbsoluteChapterNumber = 0 });
            Update.Table("Chapters").Set(new { SceneAbsoluteChapterNumber = DBNull.Value }).Where(new { SceneAbsoluteChapterNumber = 0 });
            Update.Table("Chapters").Set(new { SceneVolumeNumber = DBNull.Value, SceneChapterNumber = DBNull.Value }).Where(new { SceneVolumeNumber = 0, SceneChapterNumber = 0 });
        }
    }
}
