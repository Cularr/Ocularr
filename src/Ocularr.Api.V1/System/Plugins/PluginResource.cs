using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V1.Provider;
using Ocularr.Http.ClientSchema;

namespace Ocularr.Api.V1.System.Plugins
{
    public class PluginResource : ProviderResource<PluginResource>
    {
        public string? Owner { get; set; }
        public PluginState State { get; set; }
        public string? GithubUrl { get; set; }
        public string? InstalledVersion { get; set; }
        public string? PendingVersion { get; set; }
        public bool PendingRemoval { get; set; }
        public string? Branch { get; set; }
        public bool InstalledByOcularr { get; set; }
        public string? AvailableVersion { get; set; }
        public PluginUpdateKind UpdateKind { get; set; }
        public string? UpdateReason { get; set; }
        public string? UpdateError { get; set; }
        public string? RollbackReason { get; set; }
        public bool UpdateAvailable { get; set; }
        public bool CanAutoUpdate { get; set; }
        public bool CanRollback { get; set; }
        public bool UpdateCheckStale { get; set; }
        public bool AutoUpdate { get; set; }
        public int? SourceId { get; set; }
        public string? SourceName { get; set; }
        public string? SourceImplementation { get; set; }
        public bool UnknownSource { get; set; }
    }

    public class PluginBulkResource : ProviderBulkResource<PluginBulkResource>
    {
        public bool? AutoUpdate { get; set; }
    }

    public static class PluginResourceMapper
    {
        public static PluginResource ToResource(this PluginUpdateStatus status, PluginDefinition definition, IPlugin? plugin)
        {
            var receipt = status.Active?.TrustedReceipt;
            var decision = status.Decision;

            return new PluginResource
            {
                Id = definition.Id,
                Name = definition.Name,
                Owner = definition.Owner,
                State = status.State,
                GithubUrl = plugin?.GithubUrl,
                InstalledVersion = status.Active?.Version?.ToNormalizedString(),
                PendingVersion = status.Pending?.Version?.ToNormalizedString(),
                PendingRemoval = status.PendingRemoval,
                Branch = receipt?.Channel,
                InstalledByOcularr = receipt != null,
                AvailableVersion = decision?.Latest?.Version?.ToNormalizedString(),
                UpdateKind = decision?.Kind ?? PluginUpdateKind.None,
                UpdateReason = decision?.Reason,
                UpdateError = status.Error,
                RollbackReason = status.RollbackReason,
                UpdateAvailable = decision?.IsAvailable ?? false,
                CanAutoUpdate = decision?.CanAutoInstall ?? false,
                CanRollback = status.CanRollback,
                UpdateCheckStale = decision?.Latest?.IsStale ?? false,
                AutoUpdate = definition.AutoUpdate && status.Source != null,
                SourceId = status.Source?.Id,
                SourceName = status.Source?.Name,
                SourceImplementation = status.Source?.Implementation,
                UnknownSource = status.Source == null,
                Implementation = definition.Implementation,
                ImplementationName = plugin?.Name ?? definition.Name,
                ConfigContract = definition.ConfigContract,
                InfoLink = plugin?.GithubUrl,
                Message = plugin?.Message,
                Fields = status.State == PluginState.Loaded ? SchemaBuilder.ToSchema(definition.Settings) : []
            };
        }

        public static PluginResource ToTemplate(this PluginSourceDefinition source, PluginKey key)
        {
            return new PluginResource
            {
                Name = key.Name,
                Owner = key.Owner,
                State = PluginState.Missing,
                SourceId = source.Id,
                SourceName = source.Name,
                SourceImplementation = source.Implementation,
                Implementation = key.Name,
                ImplementationName = key.Name,
                ConfigContract = nameof(NzbDrone.Core.ThingiProvider.NullConfig)
            };
        }
    }
}
