using System.Data;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(30)]
    public class add_volume_folder_format_to_naming_config : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("NamingConfig").AddColumn("VolumeFolderFormat").AsString().Nullable();
            Execute.WithConnection(ConvertConfig);
            Execute.Sql("DELETE FROM \"Config\" WHERE \"Key\" = 'volumefolderformat'");
            Execute.Sql("DELETE FROM \"Config\" WHERE \"Key\" = 'usevolumefolder'");
        }

        private void ConvertConfig(IDbConnection conn, IDbTransaction tran)
        {
            using (var namingConfigCmd = conn.CreateCommand())
            {
                namingConfigCmd.Transaction = tran;
                namingConfigCmd.CommandText = "SELECT \"Value\" FROM \"Config\" WHERE \"Key\" = 'volumefolderformat'";
                var volumeFormat = "Volume {volume}";

                using (var namingConfigReader = namingConfigCmd.ExecuteReader())
                {
                    while (namingConfigReader.Read())
                    {
                        // only getting one column, so its index is 0
                        volumeFormat = namingConfigReader.GetString(0);

                        volumeFormat = volumeFormat.Replace("%sn", "{Series Title}")
                                                   .Replace("%s.n", "{Series.Title}")
                                                   .Replace("%s", "{volume}")
                                                   .Replace("%0s", "{volume:00}")
                                                   .Replace("%e", "{episode}")
                                                   .Replace("%0e", "{episode:00}");
                    }
                }

                using (var updateCmd = conn.CreateCommand())
                {
                    var text = string.Format("UPDATE \"NamingConfig\" " +
                                             "SET \"VolumeFolderFormat\" = '{0}'",
                                             volumeFormat);

                    updateCmd.Transaction = tran;
                    updateCmd.CommandText = text;
                    updateCmd.ExecuteNonQuery();
                }
            }
        }
    }
}
