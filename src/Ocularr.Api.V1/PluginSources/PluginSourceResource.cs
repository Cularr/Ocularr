using NLog;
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
    private readonly Logger _logger;

    public PluginSourceResourceMapper(IPluginSourceFactory sourceFactory, IPluginService pluginService, Logger logger)
    {
        _sourceFactory = sourceFactory;
        _pluginService = pluginService;
        _logger = logger;
    }

    public override PluginSourceResource ToResource(PluginSourceDefinition definition)
    {
        var resource = base.ToResource(definition);
        var key = GetPluginKey(definition);

        if (key.Owner == null || key.Name == null)
        {
            return resource;
        }

        resource.PluginOwner = key.Owner;
        resource.PluginName = key.Name;
        resource.PluginId = _pluginService.FindDefinition(key.Owner, key.Name)?.Id;

        return resource;
    }

    public PluginKey GetPluginKey(PluginSourceDefinition definition)
    {
        if (_sourceFactory.GetAvailableProviders().All(p => p.GetType().Name != definition.Implementation))
        {
            _logger.Debug("Plugin source {0} uses {1}, which is not loaded", definition.Name, definition.Implementation);
            return default;
        }

        try
        {
            var key = _sourceFactory.GetInstance(definition).GetPluginKey();

            return key.Owner == null || key.Name == null ? default : key;
        }
        catch (Exception ex)
        {
            _logger.Warn(ex, "Unable to read the plugin of source {0}", definition.Name);
            return default;
        }
    }
}
