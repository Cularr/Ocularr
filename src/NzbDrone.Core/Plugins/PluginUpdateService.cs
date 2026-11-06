using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Plugins.Sources;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginUpdateService
    {
        PluginUpdateStatus GetStatus(PluginDefinition definition, bool refresh = false);
        List<PluginUpdateStatus> GetStatuses(bool refresh = false);
    }

    public class PluginUpdateStatus
    {
        public PluginDefinition Definition { get; set; }
        public PluginState State { get; set; }
        public InstalledPlugin Active { get; set; }
        public InstalledPlugin Pending { get; set; }
        public InstalledPlugin Previous { get; set; }
        public bool PendingRemoval { get; set; }
        public bool CanRollback { get; set; }
        public PluginSourceDefinition Source { get; set; }
        public PluginUpdateDecision Decision { get; set; }
        public string Error { get; set; }
        public string RollbackReason { get; set; }

        public InstalledPlugin Installed => PendingRemoval ? null : Pending ?? Active;
    }

    public class PluginUpdateService : IPluginUpdateService
    {
        private readonly IPluginService _pluginService;
        private readonly IPluginSourceFactory _sourceFactory;
        private readonly IPluginFolderService _folderService;
        private readonly Logger _logger;

        public PluginUpdateService(IPluginService pluginService, IPluginSourceFactory sourceFactory, IPluginFolderService folderService, Logger logger)
        {
            _pluginService = pluginService;
            _sourceFactory = sourceFactory;
            _folderService = folderService;
            _logger = logger;
        }

        public List<PluginUpdateStatus> GetStatuses(bool refresh = false)
        {
            return _pluginService.GetStoredDefinitions().Select(d => GetStatus(d, refresh)).ToList();
        }

        public PluginUpdateStatus GetStatus(PluginDefinition definition, bool refresh = false)
        {
            var folder = _folderService.GetState(definition.Owner, definition.Name);
            var status = new PluginUpdateStatus
            {
                Definition = definition,
                State = _pluginService.GetState(definition),
                Active = folder.Active,
                Pending = folder.Pending,
                Previous = folder.Previous,
                PendingRemoval = folder.PendingRemoval,
                CanRollback = folder.CanRollback,
                RollbackReason = folder.Active?.Receipt?.RollbackReason,
                Source = _pluginService.GetSource(definition)
            };

            if (status.Source == null || status.Installed == null)
            {
                return status;
            }

            try
            {
                var source = _sourceFactory.GetInstance(status.Source);

                status.Decision = source.Evaluate(status.Installed, source.GetLatestRelease(refresh));
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to check updates for {0}/{1}", definition.Owner, definition.Name);
                status.Error = ex.Message;
            }

            return status;
        }
    }
}
