using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.System.Plugins;
using Ocularr.Http.ClientSchema;

namespace NzbDrone.Api.Test.System.Plugins
{
    public class ControllerPluginSettingsValidator : AbstractValidator<ControllerPluginSettings>
    {
        public ControllerPluginSettingsValidator()
        {
            RuleFor(c => c.Limit).GreaterThan(0);
        }
    }

    public class ControllerPluginSettings : IProviderConfig
    {
        private static readonly ControllerPluginSettingsValidator Validator = new();

        [FieldDefinition(0)]
        public int Limit { get; set; } = 5;

        public string State { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }

    public class ControllerPlugin : Plugin<ControllerPluginSettings>
    {
        public override string Name => "Plugin";
        public override string Owner => "owner";
        public override string GithubUrl => "https://github.com/owner/Plugin";

        public string LastAction { get; private set; }
        public int LastLimit { get; private set; }
        public string LastState { get; private set; }
        public bool Reject { get; set; }

        protected override ValidationResult Test(ControllerPluginSettings settings)
        {
            LastLimit = settings.Limit;
            LastState = settings.State;

            return Reject ? new ValidationResult(new[] { new ValidationFailure(string.Empty, "rejected") }) : new ValidationResult();
        }

        protected override object RequestAction(string action, IDictionary<string, string> query, ControllerPluginSettings settings)
        {
            LastAction = action;
            LastLimit = settings.Limit;
            LastState = settings.State;

            return action == "custom" ? new { ok = true } : null;
        }
    }

    public abstract class PluginControllerFixtureBase : TestBase<PluginController>
    {
        protected PluginDefinition _definition;
        protected ControllerPlugin _plugin;
        protected List<PluginSourceDefinition> _sources;
        protected Dictionary<int, (string Owner, string Name)> _sourceKeys;
        protected Dictionary<(string Owner, string Name), PluginFolderState> _folders;
        protected Mock<IPluginService> _pluginService;
        protected Mock<IPluginUpdateService> _updateService;
        protected Mock<IPluginSourceFactory> _sourceFactory;
        protected Mock<IPluginFolderService> _folderService;
        protected Mock<IManageCommandQueue> _commandQueue;
        protected Mock<IInstallPluginService> _installService;
        protected Mock<ILocalizationService> _localization;
        protected List<Command> _queued;
        private IPluginSource _availableSource;

        [SetUp]
        public void Setup()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Plugin", Settings = NullConfig.Instance };
            _plugin = new ControllerPlugin();
            _sources = new List<PluginSourceDefinition>();
            _sourceKeys = new Dictionary<int, (string Owner, string Name)>();
            _folders = new Dictionary<(string Owner, string Name), PluginFolderState>();
            _queued = new List<Command>();

            _pluginService = Mocker.GetMock<IPluginService>();
            _pluginService.Setup(s => s.GetInstalledPlugins()).Returns(new List<IPlugin>());
            _pluginService.Setup(s => s.GetStoredDefinitions()).Returns(() => new List<PluginDefinition> { _definition });
            _pluginService.Setup(s => s.FindDefinition(1)).Returns(() => _definition);
            _pluginService.Setup(s => s.FindDefinition(It.IsAny<string>(), It.IsAny<string>()))
                          .Returns<string, string>((o, n) => Plugin.IsSameKey(new PluginKey(o, n), new PluginKey(_definition.Owner, _definition.Name)) ? _definition : null);

            _updateService = Mocker.GetMock<IPluginUpdateService>();
            _updateService.Setup(s => s.GetStatus(It.IsAny<PluginDefinition>(), false))
                          .Returns<PluginDefinition, bool>((d, _) => new PluginUpdateStatus { Definition = d, State = PluginState.Missing });

            _availableSource = new Mock<IPluginSource>().Object;

            _sourceFactory = Mocker.GetMock<IPluginSourceFactory>();
            _sourceFactory.Setup(s => s.All()).Returns(() => _sources);
            _sourceFactory.Setup(s => s.GetAvailableProviders()).Returns(new List<IPluginSource> { _availableSource });
            _sourceFactory.Setup(s => s.Find(It.IsAny<int>())).Returns<int>(id => _sources.FirstOrDefault(s => s.Id == id));
            _sourceFactory.Setup(s => s.GetInstance(It.IsAny<PluginSourceDefinition>()))
                          .Returns<PluginSourceDefinition>(d =>
                          {
                              var source = new Mock<IPluginSource>();
                              source.Setup(s => s.GetPluginKey()).Returns(_sourceKeys.TryGetValue(d.Id, out var key) ? new PluginKey(key.Owner, key.Name) : default);

                              return source.Object;
                          });

            _folderService = Mocker.GetMock<IPluginFolderService>();
            _folderService.Setup(s => s.GetState(It.IsAny<string>(), It.IsAny<string>()))
                          .Returns<string, string>((o, n) => _folders.FirstOrDefault(f => Plugin.IsSameKey(new PluginKey(f.Key.Owner, f.Key.Name), new PluginKey(o, n))).Value ?? new PluginFolderState());

            _localization = Mocker.GetMock<ILocalizationService>();
            _localization.Setup(s => s.GetLocalizedString(It.IsAny<string>())).Returns<string>(k => k);
            _localization.Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                         .Returns<string, Dictionary<string, object>>((k, t) => $"{k}:{t["version"]}");

            _commandQueue = Mocker.GetMock<IManageCommandQueue>();
            _commandQueue.Setup(s => s.All()).Returns(new List<CommandModel>());
            _commandQueue.Setup(s => s.Push(It.IsAny<InstallPluginCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()))
                         .Callback<InstallPluginCommand, CommandPriority, CommandTrigger>((c, _, _) => _queued.Add(c))
                         .Returns(new CommandModel { Id = 7 });
            _commandQueue.Setup(s => s.Push(It.IsAny<UninstallPluginCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()))
                         .Callback<UninstallPluginCommand, CommandPriority, CommandTrigger>((c, _, _) => _queued.Add(c))
                         .Returns(new CommandModel { Id = 8 });
            _commandQueue.Setup(s => s.Push(It.IsAny<RollbackPluginCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()))
                         .Callback<RollbackPluginCommand, CommandPriority, CommandTrigger>((c, _, _) => _queued.Add(c))
                         .Returns(new CommandModel { Id = 9 });
            _commandQueue.Setup(s => s.Push(It.IsAny<RestartCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()))
                         .Callback<RestartCommand, CommandPriority, CommandTrigger>((c, _, _) => _queued.Add(c))
                         .Returns(new CommandModel { Id = 10 });

            _installService = Mocker.GetMock<IInstallPluginService>();

            Subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            Subject.Url = Mock.Of<IUrlHelper>();
        }

        protected void GivenSource(int id, string owner, string name, string sourceName = null)
        {
            _sources.Add(new PluginSourceDefinition { Id = id, Name = sourceName ?? $"{owner}/{name}", Implementation = _availableSource.GetType().Name, Settings = NullConfig.Instance });
            _sourceKeys[id] = (owner, name);
        }

        protected void GivenInstalled(string owner, string name)
        {
            _folders[(owner, name)] = new PluginFolderState { Active = Installed("1.0.0") };
        }

        protected void GivenLoaded()
        {
            _definition.Implementation = nameof(ControllerPlugin);
            _definition.Settings = new ControllerPluginSettings { State = "stored" };
            _definition.SourceId = 1;
            GivenSource(1, "owner", "Plugin");
            GivenInstalled("owner", "Plugin");

            _pluginService.Setup(s => s.GetPlugin(1)).Returns(_plugin);
            _pluginService.Setup(s => s.GetDefinition(_plugin)).Returns(() => _definition);
            _pluginService.Setup(s => s.GetSource(It.IsAny<PluginDefinition>())).Returns(() => _sources[0]);
            _updateService.Setup(s => s.GetStatus(It.IsAny<PluginDefinition>(), false))
                          .Returns<PluginDefinition, bool>((d, _) => new PluginUpdateStatus { Definition = d, State = PluginState.Loaded, Active = Installed("1.0.0"), Source = _sources[0] });
        }

        protected PluginResource GivenStatus(PluginUpdateStatus status)
        {
            status.Definition = _definition;
            _updateService.Setup(s => s.GetStatus(_definition, false)).Returns(status);

            return Subject.GetPlugins().Value.Single();
        }

        protected static InstalledPlugin Installed(string version, bool receipt = true)
        {
            return new InstalledPlugin
            {
                Receipt = receipt ? new PluginReceipt { Version = version, Channel = "develop" } : null,
                MatchesReceipt = receipt,
                FileVersion = NuGetVersion.Parse(version)
            };
        }

        protected static List<Field> LimitFields(int limit, int? source = null, bool? autoUpdate = null, int? version = null)
        {
            var fields = new List<Field> { new Field { Name = "limit", Value = limit } };

            if (source != null)
            {
                fields.Add(new Field { Name = "pluginSource", Value = source });
            }

            if (autoUpdate != null)
            {
                fields.Add(new Field { Name = "pluginAutoUpdate", Value = autoUpdate });
            }

            if (version != null)
            {
                fields.Add(new Field { Name = "pluginVersion", Value = version });
            }

            return fields;
        }

        protected static List<Field> SourceField(int source)
        {
            return new List<Field> { new Field { Name = "pluginSource", Value = source } };
        }
    }
}
