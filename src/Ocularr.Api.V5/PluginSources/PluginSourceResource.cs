using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V5.Provider;

namespace Ocularr.Api.V5.PluginSources;

public class PluginSourceResource : ProviderResource<PluginSourceResource>
{
}

public class PluginSourceResourceMapper : ProviderResourceMapper<PluginSourceResource, PluginSourceDefinition>
{
}
