using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.ThingiProvider;
using Ocularr.Http;
using Ocularr.Http.ClientSchema;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V5.System.Plugins
{
    [V5ApiController("system/plugins")]
    public class PluginController : RestController<PluginResource>
    {
        private readonly IPluginService _pluginService;
        private readonly IPluginUpdateService _updateService;

        public PluginController(IPluginService pluginService, IPluginUpdateService updateService)
        {
            _pluginService = pluginService;
            _updateService = updateService;
        }

        protected override PluginResource GetResourceById(int id)
        {
            var definition = _pluginService.FindDefinition(id) ?? throw new NotFoundException();

            return ToResource(definition);
        }

        [HttpGet]
        [Produces("application/json")]
        public List<PluginResource> GetPlugins()
        {
            var loaded = _pluginService.GetInstalledPlugins()
                .Select(p => _pluginService.GetDefinition(p))
                .ToList();

            var stale = _pluginService.GetStoredDefinitions()
                .Where(d => loaded.All(l => l.Id != d.Id));

            return loaded.Concat(stale).Select(ToResource).ToList();
        }

        [RestPutById]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Results<Accepted<PluginResource>, NotFound> UpdatePlugin([FromRoute] int id, [FromBody] PluginResource resource)
        {
            var definition = _pluginService.FindDefinition(id);

            if (definition == null)
            {
                return TypedResults.NotFound();
            }

            var plugin = _pluginService.GetPlugin(id);

            if (plugin == null)
            {
                _pluginService.SetAutoUpdate(id, resource.AutoUpdate);

                return TypedAccepted(id);
            }

            var existing = _pluginService.GetDefinition(plugin);
            var settingsType = plugin.ConfigContract ?? typeof(NullConfig);

            _pluginService.Update(new PluginDefinition
            {
                Id = existing.Id,
                AutoUpdate = resource.AutoUpdate,
                Settings = settingsType == typeof(NullConfig)
                    ? NullConfig.Instance
                    : (IProviderConfig)SchemaBuilder.ReadFromSchema(resource.Fields, settingsType, existing.Settings)
            });

            return TypedAccepted(existing.Id);
        }

        [RestDeleteById]
        public Results<NoContent, NotFound, BadRequest<string>> DeletePlugin(int id)
        {
            var definition = _pluginService.FindDefinition(id);

            if (definition == null)
            {
                return TypedResults.NotFound();
            }

            if (_pluginService.GetState(definition) == PluginState.Loaded)
            {
                return TypedResults.BadRequest("Plugin is loaded, uninstall it instead");
            }

            _pluginService.Delete(id);

            return TypedResults.NoContent();
        }

        private PluginResource ToResource(PluginDefinition definition)
        {
            var plugin = _pluginService.GetPlugin(definition.Id);

            if (plugin != null)
            {
                definition = _pluginService.GetDefinition(plugin);
            }

            return _updateService.GetStatus(definition).ToResource(definition, plugin);
        }
    }
}
