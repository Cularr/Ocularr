using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.PluginSources;

public class PluginSourceResource : ProviderResource<PluginSourceResource>
{
}

public class PluginSourceResourceMapper : ProviderResourceMapper<PluginSourceResource, PluginSourceDefinition>
{
}
