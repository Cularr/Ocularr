using System.Linq;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.ThingiProvider;
using Ocularr.Api.V1.System.Plugins;

namespace NzbDrone.Api.Test.System.Plugins
{
    [TestFixture]
    public class PluginControllerFixture : PluginControllerFixtureBase
    {
        [TestCase(PluginUpdateKind.Upgrade, true, true)]
        [TestCase(PluginUpdateKind.Rebuild, true, true)]
        [TestCase(PluginUpdateKind.Switch, true, false)]
        [TestCase(PluginUpdateKind.Unknown, false, false)]
        [TestCase(PluginUpdateKind.None, false, false)]
        public void should_report_update_from_shared_decision(PluginUpdateKind kind, bool available, bool auto)
        {
            var latest = new RemotePlugin { Version = NuGetVersion.Parse("2.0.0") };

            var resource = GivenStatus(new PluginUpdateStatus
            {
                State = PluginState.FailedToLoad,
                Active = Installed("1.0.0"),
                Decision = new PluginUpdateDecision(kind, latest, "reason")
            });

            resource.UpdateKind.Should().Be(kind);
            resource.UpdateAvailable.Should().Be(available);
            resource.CanAutoUpdate.Should().Be(auto);
            resource.AvailableVersion.Should().Be("2.0.0");
            resource.InstalledVersion.Should().Be("1.0.0");
        }

        [Test]
        public void should_describe_active_folder_and_show_pending_version()
        {
            var resource = GivenStatus(new PluginUpdateStatus
            {
                State = PluginState.Loaded,
                Active = Installed("1.0.0", false),
                Pending = Installed("1.1.0"),
                CanRollback = true
            });

            resource.InstalledVersion.Should().Be("1.0.0");
            resource.PendingVersion.Should().Be("1.1.0");
            resource.Branch.Should().BeNull();
            resource.InstalledByOcularr.Should().BeFalse();
            resource.CanRollback.Should().BeTrue();
            resource.UpdateAvailable.Should().BeFalse();
        }

        [Test]
        public void should_report_check_error()
        {
            var resource = GivenStatus(new PluginUpdateStatus { State = PluginState.Loaded, Active = Installed("1.0.0"), Error = "offline" });

            resource.UpdateError.Should().Be("offline");
            resource.UpdateAvailable.Should().BeFalse();
        }

        [Test]
        public void should_describe_loaded_plugin_like_a_provider()
        {
            GivenLoaded();

            var resource = Subject.GetPlugins().Value.Single();

            resource.Implementation.Should().Be(nameof(ControllerPlugin));
            resource.ImplementationName.Should().Be("Plugin");
            resource.ConfigContract.Should().Be(nameof(ControllerPluginSettings));
            resource.InfoLink.Should().Be("https://github.com/owner/Plugin");
            resource.Fields.Select(f => f.Name).Should().Equal("pluginSource", "pluginAutoUpdate", "pluginVersion", "limit");
        }

        [Test]
        public void should_show_rollback_reason()
        {
            var resource = GivenStatus(new PluginUpdateStatus { State = PluginState.Missing, RollbackReason = "failed to load" });

            resource.RollbackReason.Should().Be("failed to load");
        }

        [Test]
        public void should_list_uninstalled_source_plugins_as_templates_with_only_a_source()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "other", Name = "Installed", Settings = NullConfig.Instance };
            GivenSource(1, "owner", "Repo", "Repo main");
            GivenSource(2, "owner", "Repo", "Repo develop");
            GivenSource(3, "other", "Installed");
            GivenInstalled("other", "Installed");

            var template = Subject.GetTemplates().Value.Should().ContainSingle().Subject;

            template.Name.Should().Be("Repo");
            template.Owner.Should().Be("owner");
            template.SourceId.Should().Be(1);
            template.Id.Should().Be(0);
            var source = template.Fields.Should().ContainSingle().Subject;
            source.Name.Should().Be("pluginSource");
            source.Value.Should().Be(1);
            source.SelectOptions.Select(o => (o.Value, o.Name)).Should().Equal((1, "Repo main"), (2, "Repo develop"));
            template.AutoUpdate.Should().BeFalse();
            template.CanRollback.Should().BeFalse();
            template.UpdateAvailable.Should().BeFalse();
        }

        [Test]
        public void should_install_template_from_chosen_source()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "nobody", Name = "Nothing", Settings = NullConfig.Instance };
            GivenSource(1, "owner", "Repo");
            GivenSource(2, "owner", "Repo");

            _installService.Setup(s => s.Install(It.Is<InstallPluginCommand>(c => c.SourceId == 2 && c.Restart)))
                           .Callback(() => _definition = new PluginDefinition { Id = 5, Owner = "owner", Name = "Repo", SourceId = 2, Settings = NullConfig.Instance });
            _pluginService.Setup(s => s.FindDefinition(5)).Returns(() => _definition);

            var result = Subject.CreatePlugin(new PluginResource { Owner = "owner", Name = "Repo", Fields = SourceField(2) });

            result.Result.Should().BeOfType<Created<PluginResource>>().Which.Value.Id.Should().Be(5);
            _queued.Should().BeEmpty();
            _pluginService.Verify(v => v.SetSource(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>()), Times.Never());
            _pluginService.Verify(v => v.SetAutoUpdate(It.IsAny<int>(), It.IsAny<bool>()), Times.Never());
        }

        [TestCase("Plugin is already installed in /plugins/owner/Other", "Install failed. Plugin is already installed in /plugins/owner/Other")]
        [TestCase("No compatible release found for Plugin Name", "Install failed. No compatible release found for Plugin Name")]
        public void should_not_store_plugin_when_install_fails(string message, string expected)
        {
            GivenSource(1, "owner", "Repo");

            _installService.Setup(s => s.Install(It.IsAny<InstallPluginCommand>()))
                           .Throws(new CommandFailedException(message));

            var ex = Assert.Throws<ValidationException>(() => Subject.CreatePlugin(new PluginResource { Owner = "owner", Name = "Repo", Fields = SourceField(1) }));

            ex.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(expected);
            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_not_install_from_unknown_source()
        {
            Assert.Throws<ValidationException>(() => Subject.CreatePlugin(new PluginResource { Owner = "owner", Name = "Repo", Fields = SourceField(9) }));

            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_not_install_from_source_of_another_plugin()
        {
            GivenSource(1, "owner", "Other");

            Assert.Throws<ValidationException>(() => Subject.CreatePlugin(new PluginResource { Owner = "owner", Name = "Repo", Fields = SourceField(1) }));

            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_not_install_plugin_twice()
        {
            GivenSource(1, "owner", "Plugin");
            GivenInstalled("owner", "Plugin");

            Assert.Throws<ValidationException>(() => Subject.CreatePlugin(new PluginResource { Owner = "owner", Name = "Plugin", Fields = SourceField(1) }));

            _queued.Should().BeEmpty();
        }
    }
}
