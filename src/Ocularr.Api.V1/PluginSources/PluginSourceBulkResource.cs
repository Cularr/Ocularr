using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.PluginSources;

public class PluginSourceBulkResource : ProviderBulkResource<PluginSourceBulkResource>
{
}

public class PluginSourceBulkResourceMapper : ProviderBulkResourceMapper<PluginSourceBulkResource, PluginSourceDefinition>
{
}
