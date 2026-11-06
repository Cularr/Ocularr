using System;
using System.Collections.Generic;
using NLog;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Plugins.Commands;

namespace NzbDrone.Core.Plugins
{
    public class PluginRollbackService : IHandle<ApplicationStartedEvent>
    {
        private readonly IPluginService _pluginService;
        private readonly IPluginFolderService _folderService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public PluginRollbackService(IPluginService pluginService, IPluginFolderService folderService, IManageCommandQueue commandQueueManager, Logger logger)
        {
            _pluginService = pluginService;
            _folderService = folderService;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public void Handle(ApplicationStartedEvent message)
        {
            var rollbacks = new List<RollbackPluginCommand>();

            foreach (var definition in _pluginService.GetStoredDefinitions())
            {
                try
                {
                    var reason = GetRollbackReason(definition);

                    if (reason != null)
                    {
                        _logger.Warn("Rolling back plugin {0}/{1}: {2}", definition.Owner, definition.Name, reason);
                        rollbacks.Add(new RollbackPluginCommand { PluginId = definition.Id, Reason = reason, Restart = false });
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to check new version of plugin {0}/{1}", definition.Owner, definition.Name);
                }
            }

            if (rollbacks.Count > 0)
            {
                rollbacks[^1].Restart = true;
            }

            rollbacks.ForEach(c => _commandQueueManager.Push(c));
        }

        private string GetRollbackReason(PluginDefinition definition)
        {
            var active = _folderService.GetActive(definition.Owner, definition.Name);

            if (active == null ||
                active.Receipt?.RollbackReason != null ||
                !_folderService.WasActivated(definition.Owner, definition.Name) ||
                !_folderService.CanRollback(definition.Owner, definition.Name))
            {
                return null;
            }

            if (_pluginService.GetState(definition) == PluginState.FailedToLoad)
            {
                return $"Version {active.Version} failed to load";
            }

            if (_pluginService.GetPlugin(definition.Id) is { } plugin &&
                _pluginService.HasUnreadableSettings(_pluginService.GetDefinition(plugin)))
            {
                return $"Version {active.Version} cannot read the stored settings";
            }

            return null;
        }
    }
}
