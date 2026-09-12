using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(2)]
    public class AddPlugins : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.TableForModel("PluginSources")
                .WithColumn("Name").AsString().NotNullable().Unique()
                .WithColumn("Implementation").AsString().NotNullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("Tags").AsString().Nullable();

            Create.TableForModel("Plugins")
                .WithColumn("Owner").AsString().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Implementation").AsString().Nullable()
                .WithColumn("Settings").AsString().Nullable()
                .WithColumn("ConfigContract").AsString().Nullable()
                .WithColumn("Tags").AsString().Nullable()
                .WithColumn("SourceId").AsInt32().Nullable()
                .WithColumn("AutoUpdate").AsBoolean().NotNullable().WithDefaultValue(false);

            Create.Index().OnTable("Plugins")
                .OnColumn("Owner").Ascending()
                .OnColumn("Name").Ascending()
                .WithOptions().Unique();
        }
    }
}
