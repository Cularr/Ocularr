using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Dapper;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginRepository : IProviderRepository<PluginDefinition>
    {
        List<PluginDefinition> AllWithoutSettings();
        IProviderConfig ReadSettings(int id, Type settingsType);
        void UpdateSource(PluginDefinition model);
        void UpdateAutoUpdate(PluginDefinition model);
        void UpdateSettings(PluginDefinition model);
    }

    public class PluginRepository : ProviderRepository<PluginDefinition>, IPluginRepository
    {
        public PluginRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public IProviderConfig ReadSettings(int id, Type settingsType)
        {
            using var conn = _database.OpenConnection();
            var body = conn.QuerySingleOrDefault<string>("SELECT \"Settings\" FROM \"Plugins\" WHERE \"Id\" = @id", new { id });

            return body.IsNullOrWhiteSpace() ? null : (IProviderConfig)JsonSerializer.Deserialize(body, settingsType, _serializerSettings);
        }

        public List<PluginDefinition> AllWithoutSettings()
        {
            var type = typeof(PluginDefinition);
            var sql = Builder().Select(type).AddSelectTemplate(type);
            var results = new List<PluginDefinition>();

            using (var conn = _database.OpenConnection())
            using (var reader = conn.ExecuteReader(sql.RawSql, sql.Parameters))
            {
                var parser = reader.GetRowParser<PluginDefinition>(type);

                while (reader.Read())
                {
                    results.Add(parser(reader));
                }
            }

            return results;
        }

        public void UpdateSource(PluginDefinition model)
        {
            SetFields(model, m => m.SourceId);
        }

        public void UpdateAutoUpdate(PluginDefinition model)
        {
            SetFields(model, m => m.AutoUpdate);
        }

        public void UpdateSettings(PluginDefinition model)
        {
            SetFields(model, m => m.Settings, m => m.ConfigContract, m => m.Implementation, m => m.AutoUpdate);
        }
    }
}
