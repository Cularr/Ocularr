using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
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
        PluginDefinition FindDefinition(string owner, string name);
        List<PluginDefinition> GetStoredDefinitions();
        PluginState GetState(PluginDefinition definition);
        bool HasUnreadableSettings(PluginDefinition definition);
        void SetAutoUpdate(int id, bool autoUpdate);
        void Delete(int id);
        PluginSourceDefinition GetSource(PluginDefinition definition);
        PluginSourceDefinition FindSource(string owner, string name);
        PluginDefinition Update(PluginDefinition definition, bool validate = true);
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
        private readonly HashSet<PluginKey> _pendingRemovals = new();
        private readonly object _definitionLock = new();
        private readonly IPluginSettingsStore _settingsStore;
        private readonly IPluginSourceMatcher _sourceMatcher;
        private readonly Logger _logger;

        public PluginService(IPluginRepository repository,
                             IPluginSourceFactory sourceFactory,
                             IPluginFolderService folderService,
                             IEventAggregator eventAggregator,
                             IEnumerable<IPlugin> installedPlugins,
                             IPluginSettingsStore settingsStore,
                             IPluginSourceMatcher sourceMatcher,
                             Logger logger)
        {
            _repository = repository;
            _sourceFactory = sourceFactory;
            _folderService = folderService;
            _eventAggregator = eventAggregator;
            _logger = logger;
            _installedPlugins = installedPlugins?.ToList() ?? new List<IPlugin>();
            _settingsStore = settingsStore;
            _sourceMatcher = sourceMatcher;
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
                return _settingsStore.EnsureDefinition(plugin, FindStoredDefinition(owner, name), IsPendingRemoval(new PluginKey(owner, name)), () => FindSource(owner, name)?.Id);
            }
        }

        public PluginDefinition FindDefinition(int id)
        {
            return GetStoredDefinitions().FirstOrDefault(d => d.Id == id);
        }

        public PluginDefinition FindDefinition(string owner, string name)
        {
            return FindStoredDefinition(owner, name);
        }

        public List<PluginDefinition> GetStoredDefinitions()
        {
            return _repository.AllWithoutSettings();
        }

        public bool HasUnreadableSettings(PluginDefinition definition)
        {
            return _settingsStore.HasUnreadableSettings(definition.Id);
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

            return source != null && _sourceMatcher.IsSourceOf(source, definition.Owner, definition.Name) ? source : null;
        }

        public PluginSourceDefinition FindSource(string owner, string name)
        {
            return _sourceFactory.All().FirstOrDefault(s => _sourceMatcher.IsSourceOf(s, owner, name));
        }

        public PluginDefinition Update(PluginDefinition definition, bool validate = true)
        {
            var stored = FindDefinition(definition.Id) ?? throw new InvalidOperationException($"Plugin {definition.Id} does not exist");
            var plugin = FindLoadedPlugin(stored) ?? throw new InvalidOperationException($"Plugin {stored.Owner}/{stored.Name} is not loaded");
            var existing = GetDefinition(plugin);

            var settings = definition.Settings;

            if (settings == null || settings.GetType() != (plugin.ConfigContract ?? typeof(NullConfig)))
            {
                throw new InvalidOperationException($"Settings for {existing.Owner}/{existing.Name} must be {plugin.ConfigContract?.Name ?? nameof(NullConfig)}");
            }

            PluginSettingsStore.KeepHiddenSettings(existing.Settings, settings);

            if (validate && settings.Validate() is { IsValid: false } result)
            {
                throw new FluentValidation.ValidationException(result.Errors);
            }

            existing.Settings = settings;
            existing.AutoUpdate = definition.AutoUpdate && GetSource(existing) != null;

            return _settingsStore.Save(existing);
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
            if (receipt?.SourceKey == null || (GetSource(definition) is { } current && _sourceMatcher.GetSourceKey(current) == receipt.SourceKey))
            {
                return;
            }

            var source = _sourceFactory.All().FirstOrDefault(s => _sourceMatcher.IsSourceOf(s, definition.Owner, definition.Name) && _sourceMatcher.GetSourceKey(s) == receipt.SourceKey);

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
            _settingsStore.Save(definition);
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

        private PluginDefinition FindStoredDefinition(string owner, string name)
        {
            return GetStoredDefinitions().FirstOrDefault(d => IsMatch(d, new PluginKey(owner, name)));
        }

        private IPlugin FindLoadedPlugin(PluginDefinition definition)
        {
            return _installedPlugins.FirstOrDefault(p => IsMatch(definition, Plugin.GetKey(p)));
        }

        private IPlugin GetPluginBySettings(Type settingsType)
        {
            return _installedPlugins.FirstOrDefault(p => p.ConfigContract == settingsType) ??
                   throw new InvalidOperationException($"No loaded plugin uses {settingsType.Name}");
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
    }
}
