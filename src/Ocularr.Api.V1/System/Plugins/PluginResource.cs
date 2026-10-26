using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using Ocularr.Http.ClientSchema;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.System.Plugins
{
    public class PluginResource : RestResource
    {
        public string? Name { get; set; }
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
        public bool UpdateAvailable { get; set; }
        public bool CanAutoUpdate { get; set; }
        public bool CanRollback { get; set; }
        public bool UpdateCheckStale { get; set; }
        public bool AutoUpdate { get; set; }
        public int? SourceId { get; set; }
        public string? SourceName { get; set; }
        public string? SourceImplementation { get; set; }
        public bool UnknownSource { get; set; }
        public string? Implementation { get; set; }
        public string? ConfigContract { get; set; }
        public List<Field> Fields { get; set; } = [];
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
                ConfigContract = definition.ConfigContract,
                Fields = status.State == PluginState.Loaded ? SchemaBuilder.ToSchema(definition.Settings) : []
            };
        }
    }
}
