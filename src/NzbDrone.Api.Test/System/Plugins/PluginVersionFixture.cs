using System.Linq;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using Ocularr.Api.V1.System.Plugins;

namespace NzbDrone.Api.Test.System.Plugins
{
    [TestFixture]
    public class PluginVersionFixture : PluginControllerFixtureBase
    {
        private void GivenVersions(string active, string latest = null, string previous = null, string pending = null, PluginState state = PluginState.Loaded)
        {
            GivenLoaded();

            var newest = latest ?? pending ?? active;
            var decision = latest != null
                ? new PluginUpdateDecision(PluginUpdateKind.Upgrade, new RemotePlugin { Version = NuGetVersion.Parse(latest) }, "Newer version")
                : new PluginUpdateDecision(PluginUpdateKind.None, new RemotePlugin { Version = NuGetVersion.Parse(newest) }, "Up to date");

            _updateService.Setup(s => s.GetStatus(It.IsAny<PluginDefinition>(), false))
                          .Returns<PluginDefinition, bool>((d, _) => new PluginUpdateStatus
                          {
                              Definition = d,
                              State = state,
                              Active = Installed(active),
                              Pending = pending == null ? null : Installed(pending),
                              Previous = previous == null ? null : Installed(previous),
                              CanRollback = previous != null || pending != null,
                              Source = _sources[0],
                              Decision = decision
                          });
        }

        private (int Value, string Name)[] VersionOptions()
        {
            return Subject.GetPlugins().Value.Single().Fields.Single(f => f.Name == "pluginVersion")
                            .SelectOptions.Select(o => (o.Value, o.Name)).ToArray();
        }

        [Test]
        public void should_offer_only_current_version_when_up_to_date()
        {
            GivenVersions("1.0.0");

            VersionOptions().Should().Equal((0, "PluginVersionCurrentLatest:1.0.0"));
        }

        [Test]
        public void should_offer_latest_version()
        {
            GivenVersions("1.0.0", latest: "1.1.0");

            VersionOptions().Should().Equal((0, "PluginVersionCurrent:1.0.0"), (1, "PluginVersionLatest:1.1.0"));
        }

        [Test]
        public void should_offer_previous_version()
        {
            GivenVersions("1.0.0", previous: "0.9.0");

            VersionOptions().Should().Equal((0, "PluginVersionCurrentLatest:1.0.0"), (2, "PluginVersionPrevious:0.9.0"));
        }

        [Test]
        public void should_offer_cancelling_pending_update()
        {
            GivenVersions("1.0.0", pending: "1.1.0");

            VersionOptions().Should().Equal((0, "PluginVersionPending:1.1.0"), (2, "PluginVersionCancelUpdate:1.0.0"));
        }

        [Test]
        public void should_describe_version_select()
        {
            GivenVersions("1.0.0");

            var field = Subject.GetPlugins().Value.Single().Fields.Single(f => f.Name == "pluginVersion");

            field.Type.Should().Be("select");
            field.Value.Should().Be(0);
            field.Label.Should().Be("PluginSettingsVersion");
            field.HelpText.Should().Be("PluginSettingsVersionHelpText");
            field.SelectOptionsProviderAction.Should().Be("getVersions");
        }

        [Test]
        public void should_return_version_options_from_action()
        {
            GivenVersions("1.0.0", latest: "1.1.0");

            var result = Subject.RequestAction("getVersions", new PluginResource { Id = 1 });

            result.Result.Should().BeOfType<ContentHttpResult>().Which.ResponseContent.Should().Contain("PluginVersionLatest:1.1.0");
        }

        [Test]
        public void should_offer_versions_for_plugin_that_failed_to_load()
        {
            GivenVersions("1.0.0", previous: "0.9.0", state: PluginState.FailedToLoad);
            _pluginService.Setup(s => s.GetPlugin(1)).Returns((IPlugin)null);

            Subject.GetPlugins().Value.Single().Fields.Select(f => f.Name).Should().Equal("pluginSource", "pluginAutoUpdate", "pluginVersion");
        }

        [Test]
        public void should_leave_source_empty_when_stored_source_no_longer_matches()
        {
            GivenLoaded();
            _definition.SourceId = 9;
            _updateService.Setup(s => s.GetStatus(It.IsAny<PluginDefinition>(), false))
                          .Returns<PluginDefinition, bool>((d, _) => new PluginUpdateStatus { Definition = d, State = PluginState.Loaded, Active = Installed("1.0.0") });

            Subject.GetPlugins().Value.Single().Fields.Single(f => f.Name == "pluginSource").Value.Should().BeNull();
        }

        [Test]
        public void should_update_to_latest_version_on_save()
        {
            GivenVersions("1.0.0", latest: "1.1.0");

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, version: 1) });

            _installService.Verify(s => s.Install(It.Is<InstallPluginCommand>(c => c.PluginId == 1 && c.SourceId == null && !c.Restart)), Times.Once());
            _queued.Should().ContainSingle().Which.Should().BeOfType<RestartCommand>();
        }

        [Test]
        public void should_show_failed_update_under_version()
        {
            GivenVersions("1.0.0", latest: "1.1.0");
            _installService.Setup(s => s.Install(It.IsAny<InstallPluginCommand>()))
                           .Throws(new CommandFailedException("No compatible release found for Plugin Name"));

            var ex = Assert.Throws<ValidationException>(() => Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, version: 1) }));

            ex.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(PluginStandardFields.VersionField);
            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_roll_back_to_previous_version_on_save()
        {
            GivenVersions("1.0.0", previous: "0.9.0");

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, version: 2) });

            _queued.Should().ContainSingle().Which.Should().BeOfType<RollbackPluginCommand>().Which.PluginId.Should().Be(1);
        }

        [Test]
        public void should_save_settings_before_rolling_back()
        {
            GivenVersions("1.0.0", previous: "0.9.0");

            var queuedAtSave = -1;
            _pluginService.Setup(s => s.Update(It.IsAny<PluginDefinition>(), false)).Callback(() => queuedAtSave = _queued.Count);

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(7, version: 2) });

            queuedAtSave.Should().Be(0);
            _queued.Should().ContainSingle().Which.Should().BeOfType<RollbackPluginCommand>();
        }

        [Test]
        public void should_keep_current_version_on_save()
        {
            GivenVersions("1.0.0", latest: "1.1.0", previous: "0.9.0");

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, version: 0) });

            _installService.Verify(s => s.Install(It.IsAny<InstallPluginCommand>()), Times.Never());
            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_reject_version_that_is_not_offered()
        {
            GivenVersions("1.0.0");

            Assert.Throws<ValidationException>(() => Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, version: 1) }));

            _installService.Verify(s => s.Install(It.IsAny<InstallPluginCommand>()), Times.Never());
            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_prefer_source_change_over_version()
        {
            GivenVersions("1.0.0", latest: "1.1.0");
            GivenSource(2, "owner", "Plugin", "Plugin develop");

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, source: 2, version: 1) });

            _installService.Verify(s => s.Install(It.Is<InstallPluginCommand>(c => c.PluginId == 1 && c.SourceId == 2 && !c.Restart)), Times.Once());
            _queued.Should().ContainSingle().Which.Should().BeOfType<RestartCommand>();
        }
    }
}
