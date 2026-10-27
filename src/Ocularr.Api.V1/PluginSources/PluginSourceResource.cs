using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.PluginSources;

public class PluginSourceResource : ProviderResource<PluginSourceResource>
{
    public string? PluginOwner { get; set; }
    public string? PluginName { get; set; }
    public int? PluginId { get; set; }
}

public class PluginSourceResourceMapper : ProviderResourceMapper<PluginSourceResource, PluginSourceDefinition>
{
    private readonly IPluginSourceFactory _sourceFactory;
    private readonly IPluginService _pluginService;

    public PluginSourceResourceMapper(IPluginSourceFactory sourceFactory, IPluginService pluginService)
    {
        _sourceFactory = sourceFactory;
        _pluginService = pluginService;
    }

    public override PluginSourceResource ToResource(PluginSourceDefinition definition)
    {
        var resource = base.ToResource(definition);

        PluginKey key;

        try
        {
            key = _sourceFactory.GetInstance(definition).GetPluginKey();
        }
        catch (Exception)
        {
            return resource;
        }

        if (key.Owner == null || key.Name == null)
        {
            return resource;
        }

        resource.PluginOwner = key.Owner;
        resource.PluginName = key.Name;
        resource.PluginId = _pluginService.FindDefinition(key.Owner, key.Name)?.Id;

        return resource;
    }
}
