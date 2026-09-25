using System.Collections.Generic;
using System.Data;
using FluentMigrator;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(20)]
    public class add_year_and_volumes_to_series : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Series").AddColumn("Year").AsInt32().Nullable();
            Alter.Table("Series").AddColumn("Volumes").AsString().Nullable();

            Execute.WithConnection(ConvertVolumes);
        }

        private void ConvertVolumes(IDbConnection conn, IDbTransaction tran)
        {
            using (var allSeriesCmd = conn.CreateCommand())
            {
                allSeriesCmd.Transaction = tran;
                allSeriesCmd.CommandText = "SELECT \"Id\" FROM \"Series\"";
                using (var allSeriesReader = allSeriesCmd.ExecuteReader())
                {
                    while (allSeriesReader.Read())
                    {
                        var seriesId = allSeriesReader.GetInt32(0);
                        var volumes = new List<dynamic>();

                        using (var volumesCmd = conn.CreateCommand())
                        {
                            volumesCmd.Transaction = tran;
                            volumesCmd.CommandText = $"SELECT \"VolumeNumber\", \"Monitored\" FROM \"Volumes\" WHERE \"SeriesId\" = {seriesId}";

                            using (var volumeReader = volumesCmd.ExecuteReader())
                            {
                                while (volumeReader.Read())
                                {
                                    var volumeNumber = volumeReader.GetInt32(0);
                                    var monitored = volumeReader.GetBoolean(1);

                                    if (volumeNumber == 0)
                                    {
                                        monitored = false;
                                    }

                                    volumes.Add(new { volumeNumber, monitored });
                                }
                            }
                        }

                        using (var updateCmd = conn.CreateCommand())
                        {
                            var text = $"UPDATE \"Series\" SET \"Volumes\" = '{volumes.ToJson()}' WHERE \"Id\" = {seriesId}";

                            updateCmd.Transaction = tran;
                            updateCmd.CommandText = text;
                            updateCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }
    }
}
