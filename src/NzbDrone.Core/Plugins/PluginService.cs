using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Plugins.Events;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.ThingiProvider.Events;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginService
    {
        List<IPlugin> GetInstalledPlugins();
        IPlugin GetPlugin(int definitionId);
        PluginDefinition GetDefinition(IPlugin plugin);
        PluginDefinition FindDefinition(int id);
        List<PluginDefinition> GetStoredDefinitions();
        PluginState GetState(PluginDefinition definition);
        void SetAutoUpdate(int id, bool autoUpdate);
        void Delete(int id);
        PluginSourceDefinition GetSource(PluginDefinition definition);
        PluginSourceDefinition FindSource(string owner, string name);
        PluginDefinition Update(PluginDefinition definition);
        int? SetSource(string owner, string name, int? sourceId);
        void Remove(string owner, string name, bool removalPending);
        void CancelRemoval(string owner, string name);
        void RestoreSource(PluginDefinition definition, PluginReceipt receipt);
        TSettings GetSettings<TSettings>()
            where TSettings : IProviderConfig, new();
        void SaveSettings<TSettings>(TSettings settings)
            where TSettings : IProviderConfig, new();
    }

    public class PluginService : IPluginService, IHandle<ApplicationStartedEvent>, IHandle<ProviderDeletedEvent<IPluginSource>>
    {
        private readonly IPluginRepository _repository;
        private readonly IPluginSourceFactory _sourceFactory;
        private readonly IPluginFolderService _folderService;
        private readonly IEventAggregator _eventAggregator;
        private readonly List<IPlugin> _installedPlugins;
        private readonly HashSet<int> _failedMigrations = new();
        private readonly HashSet<PluginKey> _pendingRemovals = new();
        private readonly object _definitionLock = new();
        private readonly Logger _logger;

        public PluginService(IPluginRepository repository,
                             IPluginSourceFactory sourceFactory,
                             IPluginFolderService folderService,
                             IEventAggregator eventAggregator,
                             IEnumerable<IPlugin> installedPlugins,
                             Logger logger)
        {
            _repository = repository;
            _sourceFactory = sourceFactory;
            _folderService = folderService;
            _eventAggregator = eventAggregator;
            _logger = logger;
            _installedPlugins = installedPlugins?.ToList() ?? new List<IPlugin>();
        }

        public List<IPlugin> GetInstalledPlugins()
        {
            lock (_pendingRemovals)
            {
                return _installedPlugins.Where(p => !IsPendingRemoval(Plugin.GetKey(p))).ToList();
            }
        }

        public IPlugin GetPlugin(int definitionId)
        {
            var definition = FindDefinition(definitionId);

            return definition == null ? null : FindLoadedPlugin(definition);
        }

        public PluginDefinition GetDefinition(IPlugin plugin)
        {
            var (owner, name) = Plugin.GetKey(plugin);

            lock (_definitionLock)
            {
                return EnsureDefinition(plugin, FindStoredDefinition(owner, name));
            }
        }

        public PluginDefinition FindDefinition(int id)
        {
            return GetStoredDefinitions().FirstOrDefault(d => d.Id == id);
        }

        public List<PluginDefinition> GetStoredDefinitions()
        {
            return _repository.AllWithoutSettings();
        }

        public PluginState GetState(PluginDefinition definition)
        {
            if (FindLoadedPlugin(definition) != null)
            {
                return PluginState.Loaded;
            }

            return _folderService.FindInstalledFolder(definition.Owner, definition.Name) != null ? PluginState.FailedToLoad : PluginState.Missing;
        }

        public void SetAutoUpdate(int id, bool autoUpdate)
        {
            var definition = FindDefinition(id) ?? throw new InvalidOperationException($"Plugin {id} does not exist");

            definition.AutoUpdate = autoUpdate && GetSource(definition) != null;
            _repository.UpdateAutoUpdate(definition);
        }

        public void Delete(int id)
        {
            lock (_folderService.SyncRoot)
            {
                var definition = FindDefinition(id) ?? throw new InvalidOperationException($"Plugin {id} does not exist");

                if (GetState(definition) == PluginState.Loaded)
                {
                    throw new InvalidOperationException($"Plugin {definition.Owner}/{definition.Name} is loaded, uninstall it instead");
                }

                if (_folderService.FindInstalledFolder(definition.Owner, definition.Name) is { } folder)
                {
                    _logger.Info("Deleting folder of plugin {0}/{1} that failed to load", definition.Owner, definition.Name);
                    _folderService.DeleteFolder(folder);
                }

                _folderService.Forget(definition.Owner, definition.Name);

                _logger.Info("Deleting stored settings of plugin {0}/{1}", definition.Owner, definition.Name);
                _repository.Delete(id);
            }
        }

        public PluginSourceDefinition GetSource(PluginDefinition definition)
        {
            var source = definition?.SourceId is { } sourceId ? _sourceFactory.Find(sourceId) : null;

            return source != null && IsSourceOf(source, definition.Owner, definition.Name) ? source : null;
        }

        public PluginSourceDefinition FindSource(string owner, string name)
        {
            return _sourceFactory.All().FirstOrDefault(s => IsSourceOf(s, owner, name));
        }

        public PluginDefinition Update(PluginDefinition definition)
        {
            var stored = FindDefinition(definition.Id) ?? throw new InvalidOperationException($"Plugin {definition.Id} does not exist");
            var plugin = FindLoadedPlugin(stored) ?? throw new InvalidOperationException($"Plugin {stored.Owner}/{stored.Name} is not loaded");
            var existing = GetDefinition(plugin);

            var settings = definition.Settings;

            if (settings == null || settings.GetType() != (plugin.ConfigContract ?? typeof(NullConfig)))
            {
                throw new InvalidOperationException($"Settings for {existing.Owner}/{existing.Name} must be {plugin.ConfigContract?.Name ?? nameof(NullConfig)}");
            }

            KeepHiddenSettings(existing.Settings, settings);

            var result = settings.Validate();

            if (!result.IsValid)
            {
                throw new FluentValidation.ValidationException(result.Errors);
            }

            existing.Settings = settings;
            existing.AutoUpdate = definition.AutoUpdate && GetSource(existing) != null;

            return Save(existing);
        }

        public int? SetSource(string owner, string name, int? sourceId)
        {
            lock (_definitionLock)
            {
                var definition = FindStoredDefinition(owner, name);
                var previous = definition?.SourceId;

                if (definition == null)
                {
                    _repository.Insert(new PluginDefinition
                    {
                        Owner = owner,
                        Name = name,
                        SourceId = sourceId,
                        Settings = NullConfig.Instance
                    });
                }
                else
                {
                    definition.SourceId = sourceId;
                    _repository.UpdateSource(definition);
                }

                lock (_pendingRemovals)
                {
                    _pendingRemovals.RemoveWhere(k => Plugin.IsSameKey(k, new PluginKey(owner, name)));
                }

                return previous;
            }
        }

        public void Remove(string owner, string name, bool removalPending)
        {
            lock (_definitionLock)
            {
                var definition = FindStoredDefinition(owner, name);

                if (removalPending || _installedPlugins.Any(p => Plugin.IsSameKey(Plugin.GetKey(p), new PluginKey(owner, name))))
                {
                    lock (_pendingRemovals)
                    {
                        _pendingRemovals.Add(new PluginKey(owner, name));
                    }
                }

                if (definition != null && !removalPending)
                {
                    _repository.Delete(definition.Id);
                }
            }
        }

        public void CancelRemoval(string owner, string name)
        {
            lock (_pendingRemovals)
            {
                _pendingRemovals.RemoveWhere(k => Plugin.IsSameKey(k, new PluginKey(owner, name)));
            }
        }

        public void RestoreSource(PluginDefinition definition, PluginReceipt receipt)
        {
            if (receipt?.SourceKey == null || (GetSource(definition) is { } current && GetSourceKey(current) == receipt.SourceKey))
            {
                return;
            }

            var source = _sourceFactory.All().FirstOrDefault(s => IsSourceOf(s, definition.Owner, definition.Name) && GetSourceKey(s) == receipt.SourceKey);

            if (source != null)
            {
                _logger.Info("Plugin {0}/{1} is installed from {2}, using that source again", definition.Owner, definition.Name, source.Name);
                SetSource(definition.Owner, definition.Name, source.Id);
            }
        }

        public TSettings GetSettings<TSettings>()
            where TSettings : IProviderConfig, new()
        {
            var plugin = GetPluginBySettings(typeof(TSettings));

            return GetDefinition(plugin).Settings is TSettings settings ? settings : new TSettings();
        }

        public void SaveSettings<TSettings>(TSettings settings)
            where TSettings : IProviderConfig, new()
        {
            var definition = GetDefinition(GetPluginBySettings(typeof(TSettings)));

            if (definition.Id == 0 || IsPendingRemoval(new PluginKey(definition.Owner, definition.Name)))
            {
                _logger.Debug("Plugin {0}/{1} is being removed, not saving its settings", definition.Owner, definition.Name);
                return;
            }

            definition.Settings = settings;
            Save(definition);
        }

        public void Handle(ApplicationStartedEvent message)
        {
            try
            {
                foreach (var (owner, name) in _folderService.TakeRemovedPlugins())
                {
                    if (FindStoredDefinition(owner, name) is { } removed)
                    {
                        _logger.Info("Deleting settings of removed plugin {0}/{1}", owner, name);
                        _repository.Delete(removed.Id);
                    }
                }

                foreach (var definition in GetStoredDefinitions())
                {
                    RestoreSource(definition, _folderService.GetActive(definition.Owner, definition.Name)?.Receipt);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to clean up plugin settings");
            }

            foreach (var plugin in _installedPlugins)
            {
                try
                {
                    GetDefinition(plugin);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to load settings for plugin {0}", plugin.Name);
                }
            }
        }

        public void Handle(ProviderDeletedEvent<IPluginSource> message)
        {
            lock (_folderService.SyncRoot)
            {
                foreach (var definition in GetStoredDefinitions().Where(d => d.SourceId == message.ProviderId))
                {
                    definition.SourceId = null;
                    _repository.UpdateSource(definition);
                }
            }
        }

        private bool IsSourceOf(PluginSourceDefinition source, string owner, string name)
        {
            try
            {
                var key = _sourceFactory.GetInstance(source).GetPluginKey();

                return key.Owner != null && Plugin.IsSameKey(key, new PluginKey(owner, name));
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read plugin source {0}", source.Name);
                return false;
            }
        }

        private string GetSourceKey(PluginSourceDefinition source)
        {
            try
            {
                return _sourceFactory.GetInstance(source).GetSourceKey();
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read plugin source {0}", source.Name);
                return null;
            }
        }

        private PluginDefinition FindStoredDefinition(string owner, string name)
        {
            return GetStoredDefinitions().FirstOrDefault(d => IsMatch(d, new PluginKey(owner, name)));
        }

        private IPlugin FindLoadedPlugin(PluginDefinition definition)
        {
            return _installedPlugins.FirstOrDefault(p => IsMatch(definition, Plugin.GetKey(p)));
        }

        private PluginDefinition EnsureDefinition(IPlugin plugin, PluginDefinition stored)
        {
            var (owner, name) = Plugin.GetKey(plugin);
            var configContract = plugin.ConfigContract ?? typeof(NullConfig);

            if (stored == null && IsPendingRemoval(new PluginKey(owner, name)))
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
                    SourceId = FindSource(owner, name)?.Id,
                    Implementation = plugin.GetType().Name,
                    Settings = CreateSettings(configContract)
                });
            }

            var storedContract = stored.ConfigContract;
            var contractChanged = !string.Equals(storedContract, configContract.Name, StringComparison.Ordinal);
            var definition = stored;

            if (definition.SourceId == null && FindSource(owner, name) is { } source)
            {
                definition.SourceId = source.Id;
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

        private PluginDefinition Save(PluginDefinition definition)
        {
            _repository.UpdateSettings(definition);
            _eventAggregator.PublishEvent(new PluginSettingsUpdatedEvent(definition));

            return definition;
        }

        private IPlugin GetPluginBySettings(Type settingsType)
        {
            return _installedPlugins.FirstOrDefault(p => p.ConfigContract == settingsType) ??
                   throw new InvalidOperationException($"No loaded plugin uses {settingsType.Name}");
        }

        private static IProviderConfig CreateSettings(Type configContract)
        {
            return configContract == typeof(NullConfig) ? NullConfig.Instance : (IProviderConfig)Activator.CreateInstance(configContract);
        }

        private bool IsPendingRemoval(PluginKey key)
        {
            lock (_pendingRemovals)
            {
                return _pendingRemovals.Any(k => Plugin.IsSameKey(k, key));
            }
        }

        private static bool IsMatch(PluginDefinition definition, PluginKey key)
        {
            return Plugin.IsSameKey(new PluginKey(definition.Owner, definition.Name), key);
        }

        private static void KeepHiddenSettings(IProviderConfig existing, IProviderConfig updated)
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
