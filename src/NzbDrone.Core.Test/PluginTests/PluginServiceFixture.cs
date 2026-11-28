using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Events;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.ThingiProvider.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginServiceFixture : CoreTest<PluginService>
    {
        private TestPlugin _plugin;
        private PluginDefinition _definition;
        private PluginSourceDefinition _source;
        private Mock<IPluginSource> _sourceInstance;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenRealDisk();
            Mocker.SetConstant<IPluginSettingsStore>(Mocker.Resolve<PluginSettingsStore>());
            Mocker.SetConstant<IPluginSourceMatcher>(Mocker.Resolve<PluginSourceMatcher>());
            Mocker.SetConstant<IPluginFolderReader>(Mocker.Resolve<PluginFolderReader>());
            _plugin = new TestPlugin();
            _definition = null;
            Mocker.GetMock<IPluginFolderService>().SetupGet(f => f.SyncRoot).Returns(new object());
            Mocker.SetConstant<IEnumerable<IPlugin>>(new[] { _plugin });

            _source = new PluginSourceDefinition { Id = 3, Name = "owner/Repo" };
            _sourceInstance = new Mock<IPluginSource>();
            _sourceInstance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("OWNER", "repo"));

            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.All()).Returns(new List<PluginSourceDefinition> { _source });
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.Find(3)).Returns(_source);
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.GetInstance(_source)).Returns(_sourceInstance.Object);

            Mocker.GetMock<IPluginRepository>()
                  .Setup(r => r.Insert(It.IsAny<PluginDefinition>()))
                  .Returns<PluginDefinition>(d =>
                  {
                      d.Id = 1;
                      _definition = d;
                      return d;
                  });
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Get(1)).Returns(() => _definition);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Find(1)).Returns(() => _definition);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.All()).Returns(() => new[] { _definition });
            Mocker.GetMock<IPluginRepository>().Setup(r => r.AllWithoutSettings()).Returns(() => _definition == null ? new List<PluginDefinition>() : new List<PluginDefinition> { _definition });
        }

        [Test]
        public void should_create_definition_with_matching_source()
        {
            var definition = Subject.GetDefinition(_plugin);

            definition.SourceId.Should().Be(3);
            definition.Implementation.Should().Be(nameof(TestPlugin));
            definition.Settings.Should().BeOfType<TestPluginSettings>();
        }

        [Test]
        public void should_find_stored_definition_by_plugin_key()
        {
            var definition = Subject.GetDefinition(_plugin);

            Subject.FindDefinition("OWNER", "repo").Should().BeSameAs(definition);
            Subject.FindDefinition("owner", "other").Should().BeNull();
        }

        [Test]
        public void should_give_plugins_provider_defaults()
        {
            IPlugin plugin = _plugin;

            plugin.Message.Should().BeNull();
            plugin.Test(new TestPluginSettings()).IsValid.Should().BeTrue();
            plugin.RequestAction("anything", new Dictionary<string, string>(), new TestPluginSettings()).Should().BeNull();
        }

        [Test]
        public void should_leave_source_unknown_when_nothing_matches()
        {
            _sourceInstance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("owner", "other"));

            Subject.GetDefinition(_plugin).SourceId.Should().BeNull();
        }

        [Test]
        public void should_keep_hidden_and_state_values_when_updating()
        {
            var stored = Subject.GetDefinition(_plugin);
            ((TestPluginSettings)stored.Settings).HiddenValue = "hidden";
            ((TestPluginSettings)stored.Settings).State = "state";

            Subject.Update(new PluginDefinition
            {
                Id = 1,
                AutoUpdate = true,
                Settings = new TestPluginSettings { Limit = 10, HiddenValue = "changed" }
            });

            var settings = (TestPluginSettings)_definition.Settings;
            settings.Limit.Should().Be(10);
            settings.HiddenValue.Should().Be("hidden");
            settings.State.Should().Be("state");
            _definition.AutoUpdate.Should().BeTrue();

            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(_definition), Times.Once());
            Mocker.GetMock<NzbDrone.Core.Messaging.Events.IEventAggregator>().Verify(e => e.PublishEvent(It.IsAny<PluginSettingsUpdatedEvent>()), Times.Once());
        }

        [Test]
        public void should_reject_invalid_settings()
        {
            Subject.GetDefinition(_plugin);

            Assert.Throws<ValidationException>(() => Subject.Update(new PluginDefinition { Id = 1, Settings = new TestPluginSettings { Limit = 0 } }));
        }

        [Test]
        public void should_save_invalid_settings_when_validation_is_skipped()
        {
            Subject.GetDefinition(_plugin);

            Subject.Update(new PluginDefinition { Id = 1, Settings = new TestPluginSettings { Limit = 0 } }, false);

            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(It.Is<PluginDefinition>(d => ((TestPluginSettings)d.Settings).Limit == 0)), Times.Once());
        }

        [Test]
        public void should_get_and_save_settings_by_type()
        {
            var settings = Subject.GetSettings<TestPluginSettings>();
            settings.State = "seen";

            Subject.SaveSettings(settings);

            ((TestPluginSettings)_definition.Settings).State.Should().Be("seen");
            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(_definition), Times.Once());
        }

        [Test]
        public void should_forget_deleted_source()
        {
            Subject.GetDefinition(_plugin);

            Subject.Handle(new ProviderDeletedEvent<IPluginSource>(3));

            _definition.SourceId.Should().BeNull();
            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSource(_definition), Times.Once());
        }

        private void GivenStaleDefinition(bool folderExists)
        {
            _definition = new PluginDefinition { Id = 4, Owner = "gone", Name = "Plugin", ConfigContract = "GoneSettings", AutoUpdate = true };
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.FindInstalledFolder("gone", "Plugin")).Returns(folderExists ? "/plugins/gone/Plugin" : null);
        }

        [Test]
        public void should_report_loaded_plugin()
        {
            var definition = Subject.GetDefinition(_plugin);

            Subject.GetState(definition).Should().Be(PluginState.Loaded);
        }

        [TestCase(true, PluginState.FailedToLoad)]
        [TestCase(false, PluginState.Missing)]
        public void should_report_stale_plugin_state(bool folderExists, PluginState state)
        {
            GivenStaleDefinition(folderExists);

            Subject.GetState(Subject.FindDefinition(4)).Should().Be(state);
        }

        [Test]
        public void should_delete_stale_plugin_settings()
        {
            GivenStaleDefinition(false);

            Subject.Delete(4);

            Mocker.GetMock<IPluginRepository>().Verify(r => r.Delete(4), Times.Once());
            Mocker.GetMock<IPluginFolderService>().Verify(f => f.DeleteFolder(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_folder_of_plugin_that_failed_to_load()
        {
            GivenStaleDefinition(true);

            Subject.Delete(4);

            Mocker.GetMock<IPluginFolderService>().Verify(f => f.DeleteFolder("/plugins/gone/Plugin"), Times.Once());
            Mocker.GetMock<IPluginRepository>().Verify(r => r.Delete(4), Times.Once());
        }

        [Test]
        public void should_cancel_pending_install_when_deleting_plugin()
        {
            GivenStaleDefinition(false);

            Subject.Delete(4);

            Mocker.GetMock<IPluginFolderService>().Verify(f => f.Forget("gone", "Plugin"), Times.Once());
        }

        [Test]
        public void should_not_delete_loaded_plugin_settings()
        {
            Subject.GetDefinition(_plugin);

            Assert.Throws<System.InvalidOperationException>(() => Subject.Delete(1));

            Mocker.GetMock<IPluginRepository>().Verify(r => r.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_change_auto_update_without_touching_settings()
        {
            GivenStaleDefinition(true);

            Subject.SetAutoUpdate(4, false);

            _definition.AutoUpdate.Should().BeFalse();
            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateAutoUpdate(_definition), Times.Once());
            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginDefinition>()), Times.Never());
        }

        [Test]
        public void should_keep_matching_values_when_plugin_changes_its_settings_type()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", ConfigContract = "OldSettings" };
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Find(1)).Returns((PluginDefinition)null);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.ReadSettings(1, typeof(TestPluginSettings))).Returns(new TestPluginSettings { Limit = 7 });

            var definition = Subject.GetDefinition(_plugin);

            ((TestPluginSettings)definition.Settings).Limit.Should().Be(7);
            Mocker.GetMock<IPluginRepository>().Verify(r => r.Insert(It.IsAny<PluginDefinition>()), Times.Never());
            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(_definition), Times.Once());
        }

        [Test]
        public void should_not_save_defaults_when_old_settings_cannot_be_read()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", ConfigContract = "OldSettings" };
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Find(1)).Returns((PluginDefinition)null);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.ReadSettings(1, typeof(TestPluginSettings))).Throws(new System.Text.Json.JsonException("bad"));

            ((TestPluginSettings)Subject.GetDefinition(_plugin).Settings).Limit.Should().Be(5);
            Subject.GetDefinition(_plugin);

            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginDefinition>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_migrate_settings_when_old_type_is_still_known()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", ConfigContract = "NewznabSettings" };
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Find(1)).Returns(new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", Settings = new NzbDrone.Core.Indexers.Newznab.NewznabSettings() });
            Mocker.GetMock<IPluginRepository>().Setup(r => r.ReadSettings(1, typeof(TestPluginSettings))).Returns(new TestPluginSettings { Limit = 9 });

            ((TestPluginSettings)Subject.GetDefinition(_plugin).Settings).Limit.Should().Be(9);

            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginDefinition>()), Times.Once());
        }

        [Test]
        public void should_remember_source_of_first_install()
        {
            Subject.SetSource("owner", "Repo", 9).Should().BeNull();

            _definition.SourceId.Should().Be(9);
            Subject.SetSource("owner", "Repo", 3).Should().Be(9);
        }

        [Test]
        public void should_use_defaults_when_stored_settings_no_longer_deserialize()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", Implementation = nameof(TestPlugin), ConfigContract = nameof(TestPluginSettings) };
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Find(1)).Throws(new System.Text.Json.JsonException("Limit is not a number"));

            ((TestPluginSettings)Subject.GetDefinition(_plugin).Settings).Limit.Should().Be(5);
            Subject.GetSettings<TestPluginSettings>().Limit.Should().Be(5);

            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginDefinition>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_settings_of_uninstalled_plugin_until_removal_is_applied()
        {
            Subject.GetDefinition(_plugin);

            Subject.Remove("owner", "Repo", true);

            Subject.GetInstalledPlugins().Should().BeEmpty();
            Subject.GetSettings<TestPluginSettings>().Limit.Should().Be(5);
            Mocker.GetMock<IPluginRepository>().Verify(r => r.Insert(It.IsAny<PluginDefinition>()), Times.Once());
            Mocker.GetMock<IPluginRepository>().Verify(r => r.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_delete_settings_once_removal_was_applied()
        {
            Subject.GetDefinition(_plugin);
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.TakeRemovedPlugins()).Returns(new List<PluginKey> { new PluginKey("OWNER", "repo") });

            Subject.Handle(new NzbDrone.Core.Lifecycle.ApplicationStartedEvent());

            Mocker.GetMock<IPluginRepository>().Verify(r => r.Delete(1), Times.Once());
        }

        [Test]
        public void should_list_plugin_again_when_removal_is_cancelled()
        {
            Subject.GetDefinition(_plugin);
            Subject.Remove("owner", "Repo", true);

            Subject.CancelRemoval("owner", "Repo");

            Subject.GetInstalledPlugins().Should().ContainSingle();
        }

        [Test]
        public void should_restore_source_the_installed_release_came_from()
        {
            var other = new PluginSourceDefinition { Id = 4, Name = "other feed" };
            var otherInstance = new Mock<IPluginSource>();
            otherInstance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("owner", "Repo"));
            otherInstance.Setup(s => s.GetSourceKey()).Returns("key-a");
            _sourceInstance.Setup(s => s.GetSourceKey()).Returns("key-b");
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.All()).Returns(new List<PluginSourceDefinition> { _source, other });
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.GetInstance(other)).Returns(otherInstance.Object);
            var definition = Subject.GetDefinition(_plugin);

            Subject.RestoreSource(definition, new PluginReceipt { SourceKey = "key-a" });

            _definition.SourceId.Should().Be(4);
        }

        [Test]
        public void should_list_plugin_again_when_reinstalled_before_restart()
        {
            Subject.GetDefinition(_plugin);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Delete(1)).Callback(() => _definition = null);

            Subject.Remove("owner", "Repo", true);
            Subject.SetSource("owner", "Repo", 3);

            Subject.GetInstalledPlugins().Should().ContainSingle();
        }

        [Test]
        public void should_not_save_settings_of_uninstalled_plugin_before_restart()
        {
            Subject.GetDefinition(_plugin);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Delete(1)).Callback(() => _definition = null);
            Subject.Remove("owner", "Repo", true);

            Subject.SaveSettings(new TestPluginSettings { Limit = 7 });

            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginDefinition>()), Times.Never());
        }

        [Test]
        public void should_block_settings_read_until_reinstall_stored_its_definition()
        {
            Subject.GetDefinition(_plugin);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Delete(1)).Callback(() => _definition = null);
            Subject.Remove("owner", "Repo", false);

            using var inserting = new System.Threading.ManualResetEventSlim();
            using var release = new System.Threading.ManualResetEventSlim();
            var inserts = 0;
            Mocker.GetMock<IPluginRepository>()
                  .Setup(r => r.Insert(It.IsAny<PluginDefinition>()))
                  .Returns<PluginDefinition>(d =>
                  {
                      System.Threading.Interlocked.Increment(ref inserts);
                      inserting.Set();
                      release.Wait();
                      d.Id = 1;
                      _definition = d;
                      return d;
                  });

            var reinstall = System.Threading.Tasks.Task.Run(() => Subject.SetSource("owner", "Repo", 3));
            inserting.Wait(5000).Should().BeTrue();

            var read = System.Threading.Tasks.Task.Run(() => Subject.GetSettings<TestPluginSettings>());
            read.Wait(300).Should().BeFalse();

            release.Set();
            System.Threading.Tasks.Task.WaitAll(new System.Threading.Tasks.Task[] { reinstall, read }, 5000).Should().BeTrue();

            inserts.Should().Be(1);
        }

        [Test]
        public void should_wait_for_running_install_before_forgetting_deleted_source()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", SourceId = 3 };
            var syncRoot = Mocker.GetMock<IPluginFolderService>().Object.SyncRoot;
            Task handled;

            lock (syncRoot)
            {
                handled = Task.Run(() => Subject.Handle(new ProviderDeletedEvent<IPluginSource>(3)));

                handled.Wait(300).Should().BeFalse();
                Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSource(It.IsAny<PluginDefinition>()), Times.Never());
            }

            handled.Wait(5000).Should().BeTrue();
            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateSource(It.Is<PluginDefinition>(d => d.SourceId == null)), Times.Once());
        }
    }
}
