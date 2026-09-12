using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V5.Provider;

namespace Ocularr.Api.V5.PluginSources;

public class PluginSourceBulkResource : ProviderBulkResource<PluginSourceBulkResource>
{
}

public class PluginSourceBulkResourceMapper : ProviderBulkResourceMapper<PluginSourceBulkResource, PluginSourceDefinition>
{
}
