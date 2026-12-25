using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.ThingiProvider;
using Ocularr.Api.V1.Provider;
using Ocularr.Api.V1.System.Plugins;

namespace NzbDrone.Api.Test.System.Plugins
{
    [TestFixture]
    public class PluginControllerChangeFixture : PluginControllerFixtureBase
    {
        [Test]
        public void should_save_standard_options_and_plugin_fields()
        {
            GivenLoaded();

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(7, autoUpdate: true) });

            _pluginService.Verify(v => v.Update(It.Is<PluginDefinition>(d => d.Id == 1 && d.AutoUpdate && ((ControllerPluginSettings)d.Settings).Limit == 7), false), Times.Once());
            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_not_save_settings_the_plugin_rejects()
        {
            GivenLoaded();
            _plugin.Reject = true;

            Assert.Throws<ValidationException>(() => Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(7) }));

            _pluginService.Verify(v => v.Update(It.IsAny<PluginDefinition>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_save_rejected_settings_when_skipping_test()
        {
            GivenLoaded();
            _plugin.Reject = true;

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(7) }, skipTesting: true);

            _pluginService.Verify(v => v.Update(It.IsAny<PluginDefinition>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_not_test_unchanged_settings()
        {
            GivenLoaded();
            _plugin.Reject = true;

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, autoUpdate: true) });

            _plugin.LastLimit.Should().Be(0);
            _pluginService.Verify(v => v.Update(It.Is<PluginDefinition>(d => d.AutoUpdate), false), Times.Once());
        }

        [Test]
        public void should_not_save_when_nothing_changed()
        {
            GivenLoaded();

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5) });

            _pluginService.Verify(v => v.Update(It.IsAny<PluginDefinition>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_validate_settings_before_testing_them()
        {
            GivenLoaded();

            Assert.Throws<ValidationException>(() => Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(0) }));

            _plugin.LastLimit.Should().Be(0);
            _pluginService.Verify(v => v.Update(It.IsAny<PluginDefinition>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_validate_unchanged_settings()
        {
            GivenLoaded();
            ((ControllerPluginSettings)_definition.Settings).Limit = 0;

            Assert.Throws<ValidationException>(() => Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(0) }));
        }

        [Test]
        public void should_save_invalid_settings_when_skipping_all_validation()
        {
            GivenLoaded();
            _plugin.Reject = true;

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(0) }, skipValidation: SkipValidation.All);

            _pluginService.Verify(v => v.Update(It.Is<PluginDefinition>(d => ((ControllerPluginSettings)d.Settings).Limit == 0), false), Times.Once());
        }

        [Test]
        public void should_only_save_standard_options_of_plugin_that_is_not_loaded()
        {
            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(7, autoUpdate: true) });

            _pluginService.Verify(v => v.SetAutoUpdate(1, true), Times.Once());
            _pluginService.Verify(v => v.Update(It.IsAny<PluginDefinition>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_switch_to_other_source_by_installing_from_it()
        {
            GivenLoaded();
            GivenSource(2, "owner", "Plugin", "Plugin develop");

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, source: 2) });

            _installService.Verify(v => v.Install(It.Is<InstallPluginCommand>(c => c.PluginId == 1 && c.SourceId == 2 && !c.Restart)), Times.Once());
            _queued.Should().ContainSingle().Which.Should().BeOfType<RestartCommand>();
        }

        [Test]
        public void should_restart_after_saving_settings_when_switching_source()
        {
            GivenLoaded();
            GivenSource(2, "owner", "Plugin", "Plugin develop");

            var queuedAtSave = -1;
            _pluginService.Setup(s => s.Update(It.IsAny<PluginDefinition>(), false)).Callback(() => queuedAtSave = _queued.Count);

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(7, source: 2) });

            queuedAtSave.Should().Be(0);
            _queued.Should().ContainSingle().Which.Should().BeOfType<RestartCommand>();
        }

        [Test]
        public void should_not_save_settings_when_switching_source_fails()
        {
            GivenLoaded();
            GivenSource(2, "owner", "Plugin", "Plugin develop");

            _installService.Setup(s => s.Install(It.IsAny<InstallPluginCommand>()))
                           .Throws(new CommandFailedException("No compatible release found for Plugin develop"));

            var ex = Assert.Throws<ValidationException>(() => Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(7, source: 2) }));

            ex.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be("Install failed. No compatible release found for Plugin develop");
            _pluginService.Verify(v => v.Update(It.IsAny<PluginDefinition>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_switch_to_source_of_another_plugin()
        {
            GivenLoaded();
            GivenSource(2, "owner", "Other");

            Assert.Throws<ValidationException>(() => Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, source: 2) }));

            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_uninstall_plugin_that_has_files()
        {
            GivenInstalled("owner", "Plugin");
            _folderService.Setup(s => s.FindInstalledFolder("owner", "Plugin")).Returns("/plugins/owner/Plugin");

            Subject.DeletePlugin(1);

            _queued.Should().ContainSingle().Which.Should().BeOfType<UninstallPluginCommand>().Which.PluginId.Should().Be(1);
            _pluginService.Verify(v => v.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_uninstall_after_queued_install()
        {
            _commandQueue.Setup(s => s.All()).Returns(new List<CommandModel>
            {
                new CommandModel { Body = new InstallPluginCommand { PluginId = 1, SourceId = 1 }, Status = CommandStatus.Queued }
            });

            Subject.DeletePlugin(1);

            _queued.Should().ContainSingle().Which.Should().BeOfType<UninstallPluginCommand>().Which.PluginId.Should().Be(1);
            _pluginService.Verify(v => v.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_delete_stale_plugin()
        {
            Subject.DeletePlugin(1);

            _pluginService.Verify(v => v.Delete(1), Times.Once());
            _queued.Should().BeEmpty();
        }

        [Test]
        public void should_test_installed_plugin_settings()
        {
            GivenLoaded();

            Assert.Throws<ValidationException>(() => Subject.Test(new PluginResource { Id = 1, Fields = LimitFields(0) }));
            Subject.Test(new PluginResource { Id = 1, Fields = LimitFields(3) });

            _plugin.LastLimit.Should().Be(3);
            _plugin.LastState.Should().Be("stored");
            ((ControllerPluginSettings)_definition.Settings).Limit.Should().Be(5);
        }

        [Test]
        public void should_test_source_of_template()
        {
            GivenSource(1, "owner", "Repo");
            _sourceFactory.Setup(s => s.Test(_sources[0])).Returns(new ValidationResult(new[] { new ValidationFailure(string.Empty, "unreachable") }));

            Assert.Throws<ValidationException>(() => Subject.Test(new PluginResource { Owner = "owner", Name = "Repo", Fields = SourceField(1) }));
        }

        [TestCase("update", typeof(InstallPluginCommand))]
        [TestCase("rollback", typeof(RollbackPluginCommand))]
        public void should_queue_update_actions(string action, global::System.Type command)
        {
            GivenLoaded();

            Subject.RequestAction(action, new PluginResource { Id = 1 });

            _queued.Should().ContainSingle().Which.Should().BeOfType(command);
        }

        [Test]
        public void should_forward_other_actions_to_plugin()
        {
            GivenLoaded();

            var result = Subject.RequestAction("custom", new PluginResource { Id = 1, Fields = LimitFields(9) });

            result.Result.Should().BeOfType<ContentHttpResult>().Which.ResponseContent.Should().Contain("true");
            _plugin.LastAction.Should().Be("custom");
            _plugin.LastLimit.Should().Be(9);
            _plugin.LastState.Should().Be("stored");
        }

        [Test]
        public void should_reject_unknown_action()
        {
            GivenLoaded();

            Subject.RequestAction("missing", new PluginResource { Id = 1 }).Result.Should().BeOfType<BadRequest>();
        }

        [Test]
        public void should_set_auto_update_in_bulk()
        {
            Subject.UpdatePlugins(new PluginBulkResource { Ids = new List<int> { 1 }, AutoUpdate = true });

            _pluginService.Verify(v => v.SetAutoUpdate(1, true), Times.Once());
        }

        [Test]
        public void should_uninstall_in_bulk_with_one_restart()
        {
            var second = new PluginDefinition { Id = 2, Owner = "owner", Name = "Second", Settings = NullConfig.Instance };
            _pluginService.Setup(s => s.FindDefinition(2)).Returns(second);
            _folderService.Setup(s => s.FindInstalledFolder(It.IsAny<string>(), It.IsAny<string>())).Returns("/plugins/folder");

            Subject.DeletePlugins(new PluginBulkResource { Ids = new List<int> { 1, 2, 1 } });

            _queued.Cast<UninstallPluginCommand>().Select(c => (c.PluginId, c.Restart)).Should().Equal((1, false), (2, true));
        }
    }
}
