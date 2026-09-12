using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using Dapper;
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

            Alter.Table("DelayProfiles").AddColumn("Items").AsString().NotNullable().WithDefaultValue("[]");

            Execute.WithConnection(MigrateDelayProfiles);

            Delete.Column("EnableUsenet").FromTable("DelayProfiles");
            Delete.Column("EnableTorrent").FromTable("DelayProfiles");
            Delete.Column("PreferredProtocol").FromTable("DelayProfiles");
            Delete.Column("UsenetDelay").FromTable("DelayProfiles");
            Delete.Column("TorrentDelay").FromTable("DelayProfiles");

            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql("DROP INDEX IF EXISTS \"IX_Blocklist_QualityId\";");
            MigrateProtocolColumn("Blocklist");
            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql(
                "CREATE INDEX \"IX_Blocklist_QualityId\" ON \"Blocklist\" (json_extract(\"Quality\", '$.quality'));");

            MigrateProtocolColumn("DownloadHistory");
        }

        private void MigrateProtocolColumn(string table)
        {
            Alter.Table(table).AddColumn("ProtocolName").AsString().Nullable();

            Execute.WithConnection((conn, tran) => MigrateProtocolValues(conn, tran, table));

            Delete.Column("Protocol").FromTable(table);
            Rename.Column("ProtocolName").OnTable(table).To("Protocol");
        }

        private static void MigrateProtocolValues(IDbConnection conn, IDbTransaction tran, string table)
        {
            var rows = conn.Query<ProtocolRow2>($"SELECT \"Id\", \"Protocol\" FROM \"{table}\"", transaction: tran)
                .Select(row => new { row.Id, ProtocolName = row.Protocol.HasValue ? ToProtocolName(row.Protocol.Value) : null })
                .ToList();

            conn.Execute($"UPDATE \"{table}\" SET \"ProtocolName\" = @ProtocolName WHERE \"Id\" = @Id", rows, transaction: tran);
        }

        private static void MigrateDelayProfiles(IDbConnection conn, IDbTransaction tran)
        {
            var rows = conn.Query<DelayProfile1>("SELECT \"Id\", \"EnableUsenet\", \"EnableTorrent\", \"PreferredProtocol\", \"UsenetDelay\", \"TorrentDelay\" FROM \"DelayProfiles\"", transaction: tran);
            var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

            var updates = rows.Select(row =>
            {
                var usenet = new DelayProfileProtocolItem2 { Protocol = "usenet", Allowed = row.EnableUsenet, Delay = row.UsenetDelay };
                var torrent = new DelayProfileProtocolItem2 { Protocol = "torrent", Allowed = row.EnableTorrent, Delay = row.TorrentDelay };
                var items = row.PreferredProtocol == 2
                    ? new List<DelayProfileProtocolItem2> { torrent, usenet }
                    : new List<DelayProfileProtocolItem2> { usenet, torrent };

                return new { row.Id, Items = JsonSerializer.Serialize(items, options) };
            }).ToList();

            conn.Execute("UPDATE \"DelayProfiles\" SET \"Items\" = @Items WHERE \"Id\" = @Id", updates, transaction: tran);
        }

        private static string ToProtocolName(int protocol)
        {
            return protocol switch
            {
                1 => "usenet",
                2 => "torrent",
                _ => "unknown"
            };
        }

        private class ProtocolRow2
        {
            public int Id { get; set; }
            public int? Protocol { get; set; }
        }

        private class DelayProfile1
        {
            public int Id { get; set; }
            public bool EnableUsenet { get; set; }
            public bool EnableTorrent { get; set; }
            public int PreferredProtocol { get; set; }
            public int UsenetDelay { get; set; }
            public int TorrentDelay { get; set; }
        }

        private class DelayProfileProtocolItem2
        {
            public string Protocol { get; set; }
            public bool Allowed { get; set; }
            public int Delay { get; set; }
        }
    }
}
