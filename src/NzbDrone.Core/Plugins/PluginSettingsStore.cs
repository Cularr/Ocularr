using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Plugins.Events;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginSettingsStore
    {
        PluginDefinition EnsureDefinition(IPlugin plugin, PluginDefinition stored, bool pendingRemoval, Func<int?> findSourceId);
        bool HasUnreadableSettings(int id);
        PluginDefinition Save(PluginDefinition definition);
    }

    public class PluginSettingsStore : IPluginSettingsStore
    {
        private readonly IPluginRepository _repository;
        private readonly IEventAggregator _eventAggregator;
        private readonly HashSet<int> _failedMigrations = new();
        private readonly Logger _logger;

        public PluginSettingsStore(IPluginRepository repository, IEventAggregator eventAggregator, Logger logger)
        {
            _repository = repository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public PluginDefinition EnsureDefinition(IPlugin plugin, PluginDefinition stored, bool pendingRemoval, Func<int?> findSourceId)
        {
            var (owner, name) = Plugin.GetKey(plugin);
            var configContract = plugin.ConfigContract ?? typeof(NullConfig);

            if (stored == null && pendingRemoval)
            {
                return new PluginDefinition
                {
                    Owner = owner,
                    Name = name,
                    Implementation = plugin.GetType().Name,
                    Settings = CreateSettings(configContract)
                };
            }

            if (stored == null)
            {
                return _repository.Insert(new PluginDefinition
                {
                    Owner = owner,
                    Name = name,
                    SourceId = findSourceId(),
                    Implementation = plugin.GetType().Name,
                    Settings = CreateSettings(configContract)
                });
            }

            var storedContract = stored.ConfigContract;
            var contractChanged = !string.Equals(storedContract, configContract.Name, StringComparison.Ordinal);
            var definition = stored;

            if (definition.SourceId == null && findSourceId() is { } sourceId)
            {
                definition.SourceId = sourceId;
                _repository.UpdateSource(definition);
            }

            var settings = ReadSettings(stored, storedContract, configContract, contractChanged);

            if (settings == null)
            {
                return new PluginDefinition
                {
                    Id = definition.Id,
                    Owner = definition.Owner,
                    Name = definition.Name,
                    SourceId = definition.SourceId,
                    AutoUpdate = definition.AutoUpdate,
                    Implementation = plugin.GetType().Name,
                    Settings = CreateSettings(configContract)
                };
            }

            definition.Settings = settings;

            if (contractChanged || definition.Implementation != plugin.GetType().Name)
            {
                definition.Implementation = plugin.GetType().Name;
                _repository.UpdateSettings(definition);
            }

            return definition;
        }

        private IProviderConfig ReadSettings(PluginDefinition definition, string storedContract, Type configContract, bool contractChanged)
        {
            if (configContract == typeof(NullConfig) || storedContract.IsNullOrWhiteSpace() || storedContract == nameof(NullConfig))
            {
                return CreateSettings(configContract);
            }

            try
            {
                if (!contractChanged)
                {
                    return _repository.Find(definition.Id)?.Settings is { } stored and not NullConfig ? stored : CreateSettings(configContract);
                }

                var settings = _repository.ReadSettings(definition.Id, configContract) ?? CreateSettings(configContract);

                _logger.Info("Settings of plugin {0}/{1} changed from {2} to {3}, kept matching values", definition.Owner, definition.Name, storedContract, configContract.Name);

                return settings;
            }
            catch (JsonException ex)
            {
                lock (_failedMigrations)
                {
                    if (_failedMigrations.Add(definition.Id))
                    {
                        _logger.Warn(ex, "Unable to read stored settings of plugin {0}/{1}, using defaults until its settings are saved", definition.Owner, definition.Name);
                    }
                }

                return null;
            }
        }

        public bool HasUnreadableSettings(int id)
        {
            lock (_failedMigrations)
            {
                return _failedMigrations.Contains(id);
            }
        }

        public PluginDefinition Save(PluginDefinition definition)
        {
            _repository.UpdateSettings(definition);
            _eventAggregator.PublishEvent(new PluginSettingsUpdatedEvent(definition));

            return definition;
        }

        public static IProviderConfig CreateSettings(Type configContract)
        {
            return configContract == typeof(NullConfig) ? NullConfig.Instance : (IProviderConfig)Activator.CreateInstance(configContract);
        }

        public static void KeepHiddenSettings(IProviderConfig existing, IProviderConfig updated)
        {
            if (existing == null || existing.GetType() != updated.GetType())
            {
                return;
            }

            var properties = updated.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0);

            foreach (var property in properties)
            {
                var field = property.GetCustomAttribute<FieldDefinitionAttribute>();

                if (field == null || field.Hidden == HiddenType.Hidden)
                {
                    property.SetValue(updated, property.GetValue(existing));
                }
            }
        }
    }
}
