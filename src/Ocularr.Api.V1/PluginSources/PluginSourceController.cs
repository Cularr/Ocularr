using NzbDrone.Core.Plugins.Sources;
using NzbDrone.SignalR;
using Ocularr.Api.V1.Provider;
using Ocularr.Http;

namespace Ocularr.Api.V1.PluginSources;

[V1ApiController]
public class PluginSourceController : ProviderControllerBase<PluginSourceResource, PluginSourceBulkResource, IPluginSource, PluginSourceDefinition>
{
    public static readonly PluginSourceResourceMapper ResourceMapper = new();
    public static readonly PluginSourceBulkResourceMapper BulkResourceMapper = new();

    public PluginSourceController(IBroadcastSignalRMessage signalRBroadcaster, IPluginSourceFactory pluginSourceFactory)
        : base(signalRBroadcaster, pluginSourceFactory, "pluginsource", ResourceMapper, BulkResourceMapper)
    {
    }
}
