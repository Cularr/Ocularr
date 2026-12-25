using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V1.PluginSources;
using Ocularr.Api.V1.Provider;
using Ocularr.Http;
using Ocularr.Http.ClientSchema;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.System.Plugins
{
    [V1ApiController("system/plugins")]
    public class PluginController : RestController<PluginResource>
    {
        private readonly IPluginService _pluginService;
        private readonly IInstallPluginService _installService;
        private readonly IPluginUpdateService _updateService;
        private readonly IPluginSourceFactory _sourceFactory;
        private readonly IPluginFolderService _folderService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly ILocalizationService _localizationService;
        private readonly PluginSourceResourceMapper _sourceMapper;

        public PluginController(IPluginService pluginService,
                                IInstallPluginService installService,
                                IPluginUpdateService updateService,
                                IPluginSourceFactory sourceFactory,
                                IPluginFolderService folderService,
                                IManageCommandQueue commandQueueManager,
                                ILocalizationService localizationService,
                                PluginSourceResourceMapper sourceMapper)
        {
            _pluginService = pluginService;
            _installService = installService;
            _updateService = updateService;
            _sourceFactory = sourceFactory;
            _folderService = folderService;
            _commandQueueManager = commandQueueManager;
            _localizationService = localizationService;
            _sourceMapper = sourceMapper;
        }

        protected override PluginResource GetResourceById(int id)
        {
            var definition = _pluginService.FindDefinition(id) ?? throw new NotFoundException();

            return ToResource(definition);
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<PluginResource>> GetPlugins()
        {
            var loaded = _pluginService.GetInstalledPlugins()
                .Select(p => _pluginService.GetDefinition(p))
                .ToList();

            var stale = _pluginService.GetStoredDefinitions()
                .Where(d => loaded.All(l => l.Id != d.Id));

            return TypedResults.Ok(loaded.Concat(stale).Select(ToResource).ToList());
        }

        [HttpGet("schema")]
        [Produces("application/json")]
        public Ok<List<PluginResource>> GetTemplates()
        {
            var templates = new List<PluginResource>();

            foreach (var source in _sourceFactory.All().OrderBy(s => s.Id))
            {
                var key = _sourceMapper.GetPluginKey(source);

                if (key.Owner == null ||
                    IsInstalled(key) ||
                    templates.Any(t => Plugin.IsSameKey(new PluginKey(t.Owner!, t.Name!), key)))
                {
                    continue;
                }

                var template = source.ToTemplate(key);

                template.Fields = PluginStandardFields.ForTemplate(GetSources(key), source.Id, _localizationService);
                templates.Add(template);
            }

            return TypedResults.Ok(templates.OrderBy(t => t.Name).ToList());
        }

        [RestPostById]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Results<Created<PluginResource>, NotFound> CreatePlugin([FromBody] PluginResource resource)
        {
            var source = GetSource(PluginStandardFields.GetSourceId(resource.Fields));
            var key = _sourceMapper.GetPluginKey(source);

            if (key.Owner == null)
            {
                throw PluginSettings.Invalid(PluginStandardFields.SourceField, $"Plugin source {source.Name} does not name a plugin");
            }

            if (resource.Name != null && !Plugin.IsSameKey(new PluginKey(resource.Owner ?? key.Owner, resource.Name), key))
            {
                throw PluginSettings.Invalid(PluginStandardFields.SourceField, $"Plugin source {source.Name} installs {key.Owner}/{key.Name}, not {resource.Owner}/{resource.Name}");
            }

            if (IsInstalled(key))
            {
                throw PluginSettings.Invalid(nameof(PluginResource.Name), $"Plugin {key.Owner}/{key.Name} is already installed");
            }

            Install(new InstallPluginCommand { SourceId = source.Id }, PluginStandardFields.SourceField);

            return TypedCreated(_pluginService.FindDefinition(key.Owner, key.Name)?.Id ?? throw new NotFoundException());
        }

        [RestPutById]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Results<Accepted<PluginResource>, NotFound> UpdatePlugin([FromRoute] int id, [FromBody] PluginResource resource, [FromQuery] bool skipTesting = false, [FromQuery] SkipValidation skipValidation = SkipValidation.None)
        {
            var definition = _pluginService.FindDefinition(id);

            if (definition == null)
            {
                return TypedResults.NotFound();
            }

            var switchTo = GetSwitchSource(definition, PluginStandardFields.GetSourceId(resource.Fields));
            var version = PluginStandardFields.GetVersion(resource.Fields, () => PluginStandardFields.GetVersionOptions(_updateService.GetStatus(definition), _localizationService));
            var autoUpdate = PluginStandardFields.GetAutoUpdate(resource.Fields) ?? definition.AutoUpdate;
            var plugin = _pluginService.GetPlugin(id);
            PluginDefinition? updated = null;

            if (plugin != null)
            {
                var existing = _pluginService.GetDefinition(plugin);
                var settings = PluginSettings.Read(plugin, resource.Fields, existing.Settings);
                var settingsChanged = settings.ToJson() != existing.Settings.ToJson();

                if (skipValidation != SkipValidation.All)
                {
                    PluginSettings.Verify(settings.Validate(), skipValidation);
                }

                if (settingsChanged || autoUpdate != existing.AutoUpdate)
                {
                    if (settingsChanged && !skipTesting)
                    {
                        PluginSettings.Verify(plugin.Test(settings), skipValidation);
                    }

                    updated = new PluginDefinition { Id = existing.Id, AutoUpdate = autoUpdate, Settings = settings };
                }
            }

            var install = switchTo != null || version == PluginVersionChoice.Latest;

            if (install)
            {
                Install(new InstallPluginCommand { PluginId = definition.Id, SourceId = switchTo?.Id, Restart = false }, switchTo != null ? PluginStandardFields.SourceField : PluginStandardFields.VersionField);
            }

            if (plugin == null)
            {
                _pluginService.SetAutoUpdate(id, autoUpdate);
            }
            else if (updated != null)
            {
                _pluginService.Update(updated, false);
            }

            if (install)
            {
                _commandQueueManager.Push(new RestartCommand());
            }
            else if (version == PluginVersionChoice.Previous)
            {
                _commandQueueManager.Push(new RollbackPluginCommand { PluginId = definition.Id });
            }

            return TypedAccepted(definition.Id);
        }

        [HttpPut("bulk")]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Ok<List<PluginResource>> UpdatePlugins([FromBody] PluginBulkResource resource)
        {
            if (!resource.Ids.Any())
            {
                throw new BadRequestException("ids must be provided");
            }

            var definitions = resource.Ids.Distinct().Select(id => _pluginService.FindDefinition(id) ?? throw new NotFoundException()).ToList();

            if (resource.AutoUpdate is { } autoUpdate)
            {
                definitions.ForEach(d => _pluginService.SetAutoUpdate(d.Id, autoUpdate));
            }

            return TypedResults.Ok(definitions.Select(d => GetResourceById(d.Id)).ToList());
        }

        [RestDeleteById]
        public Results<NoContent, NotFound> DeletePlugin(int id)
        {
            var definition = _pluginService.FindDefinition(id);

            if (definition == null)
            {
                return TypedResults.NotFound();
            }

            Remove(definition, true);

            return TypedResults.NoContent();
        }

        [HttpDelete("bulk")]
        [Consumes("application/json")]
        public NoContent DeletePlugins([FromBody] PluginBulkResource resource)
        {
            var definitions = resource.Ids.Distinct().Select(id => _pluginService.FindDefinition(id) ?? throw new NotFoundException()).ToList();
            var lastUninstall = definitions.LastOrDefault(HasFiles);

            definitions.ForEach(d => Remove(d, d == lastUninstall));

            return TypedResults.NoContent();
        }

        [SkipValidation(true, false)]
        [HttpPost("test")]
        [Consumes("application/json")]
        public NoContent Test([FromBody] PluginResource resource, [FromQuery] SkipValidation skipValidation = SkipValidation.None)
        {
            var plugin = resource.Id > 0 ? _pluginService.GetPlugin(resource.Id) : null;

            if (plugin == null)
            {
                PluginSettings.Verify(_sourceFactory.Test(GetSource(PluginStandardFields.GetSourceId(resource.Fields))), skipValidation);

                return TypedResults.NoContent();
            }

            var settings = PluginSettings.Read(plugin, resource.Fields, _pluginService.GetDefinition(plugin).Settings);

            if (skipValidation != SkipValidation.All)
            {
                PluginSettings.Verify(settings.Validate(), skipValidation);
            }

            PluginSettings.Verify(plugin.Test(settings), skipValidation);

            return TypedResults.NoContent();
        }

        [SkipValidation]
        [HttpPost("action/{name}")]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Results<ContentHttpResult, BadRequest> RequestAction([FromRoute] string name, [FromBody] PluginResource resource)
        {
            var definition = _pluginService.FindDefinition(resource.Id);

            if (definition == null)
            {
                return TypedResults.BadRequest();
            }

            var data = name switch
            {
                "update" => (object?)new { commandId = _commandQueueManager.Push(new InstallPluginCommand { PluginId = definition.Id }).Id },
                "rollback" => new { commandId = _commandQueueManager.Push(new RollbackPluginCommand { PluginId = definition.Id }).Id },
                PluginStandardFields.VersionsAction => new { options = PluginStandardFields.GetVersionOptions(_updateService.GetStatus(definition), _localizationService) },
                _ => RequestPluginAction(definition.Id, name, resource.Fields)
            };

            if (data == null)
            {
                return TypedResults.BadRequest();
            }

            return TypedResults.Content(data.ToJson(), "application/json");
        }

        private object? RequestPluginAction(int id, string name, List<Field> fields)
        {
            var plugin = _pluginService.GetPlugin(id);

            if (plugin == null)
            {
                return null;
            }

            var settings = PluginSettings.Read(plugin, fields, _pluginService.GetDefinition(plugin).Settings);

            return plugin.RequestAction(name, Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString()), settings);
        }

        private void Remove(PluginDefinition definition, bool restart)
        {
            if (HasFiles(definition))
            {
                _commandQueueManager.Push(new UninstallPluginCommand { PluginId = definition.Id, Restart = restart });
            }
            else
            {
                _pluginService.Delete(definition.Id);
            }
        }

        private bool HasFiles(PluginDefinition definition)
        {
            return _pluginService.GetPlugin(definition.Id) != null ||
                   _folderService.FindInstalledFolder(definition.Owner, definition.Name) != null ||
                   _commandQueueManager.All().Any(c => c.Body is InstallPluginCommand { PluginId: var id } &&
                                                       id == definition.Id &&
                                                       c.Status is CommandStatus.Queued or CommandStatus.Started);
        }

        private bool IsInstalled(PluginKey key)
        {
            var state = _folderService.GetState(key.Owner, key.Name);

            return (!state.PendingRemoval && (state.Active != null || state.Pending != null)) ||
                   _pluginService.GetInstalledPlugins().Any(p => Plugin.IsSameKey(Plugin.GetKey(p), key));
        }

        private void Install(InstallPluginCommand command, string field)
        {
            try
            {
                _installService.Install(command);
            }
            catch (CommandFailedException ex)
            {
                throw PluginSettings.Invalid(field, $"Install failed. {ex.Message}");
            }
        }

        private PluginSourceDefinition GetSource(int? sourceId)
        {
            return (sourceId is { } id ? _sourceFactory.Find(id) : null) ??
                   throw PluginSettings.Invalid(PluginStandardFields.SourceField, "Plugin source does not exist");
        }

        private PluginSourceDefinition? GetSwitchSource(PluginDefinition definition, int? sourceId)
        {
            if (sourceId == null || sourceId == _pluginService.GetSource(definition)?.Id)
            {
                return null;
            }

            var source = GetSource(sourceId);

            if (!Plugin.IsSameKey(_sourceMapper.GetPluginKey(source), new PluginKey(definition.Owner, definition.Name)))
            {
                throw PluginSettings.Invalid(PluginStandardFields.SourceField, $"Plugin source {source.Name} does not install {definition.Owner}/{definition.Name}");
            }

            return source;
        }

        private List<PluginSourceDefinition> GetSources(PluginKey key)
        {
            return _sourceFactory.All().Where(s => Plugin.IsSameKey(_sourceMapper.GetPluginKey(s), key)).OrderBy(s => s.Id).ToList();
        }

        private PluginResource ToResource(PluginDefinition definition)
        {
            var plugin = _pluginService.GetPlugin(definition.Id);

            if (plugin != null)
            {
                definition = _pluginService.GetDefinition(plugin);
            }

            var status = _updateService.GetStatus(definition);
            var resource = status.ToResource(definition, plugin);

            resource.Owner = (status.Source != null ? _sourceMapper.GetPluginKey(status.Source).Owner : null) ?? definition.Owner;
            resource.Fields = PluginStandardFields.ForPlugin(status, GetSources(new PluginKey(definition.Owner, definition.Name)), _localizationService)
                                                  .Concat(resource.Fields)
                                                  .ToList();

            return resource;
        }
    }
}
