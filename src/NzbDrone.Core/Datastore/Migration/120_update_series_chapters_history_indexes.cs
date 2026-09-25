using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(120)]
    public class update_series_chapters_history_indexes : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.Index().OnTable("Chapters").OnColumn("SeriesId").Ascending()
                                              .OnColumn("ReleaseDate").Ascending();

            Delete.Index().OnTable("History").OnColumn("ChapterId");
            Create.Index().OnTable("History").OnColumn("ChapterId").Ascending()
                                             .OnColumn("Date").Descending();

            Delete.Index().OnTable("History").OnColumn("DownloadId");
            Create.Index().OnTable("History").OnColumn("DownloadId").Ascending()
                                             .OnColumn("Date").Descending();
        }
    }
}
