using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class InstallPluginServiceUpdateFixture : InstallPluginServiceFixtureBase
    {
        [TestCase(PluginState.Loaded, PluginUpdateKind.Upgrade)]
        [TestCase(PluginState.FailedToLoad, PluginUpdateKind.Upgrade)]
        [TestCase(PluginState.Loaded, PluginUpdateKind.Rebuild)]
        public void should_auto_update_enabled_plugins_and_restart_once(PluginState state, PluginUpdateKind kind)
        {
            GivenStoredPlugin(state);
            GivenDecision(kind);

            Subject.Execute(new CheckPluginUpdatesCommand());
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(NewAssembly);
            VerifyRestarts(1);
        }

        [TestCase(PluginUpdateKind.None)]
        [TestCase(PluginUpdateKind.Unknown)]
        [TestCase(PluginUpdateKind.Switch)]
        public void should_not_auto_install_without_upgrade_or_rebuild(PluginUpdateKind kind)
        {
            GivenStoredPlugin(PluginState.FailedToLoad);
            GivenDecision(kind);

            Subject.Execute(new CheckPluginUpdatesCommand());

            VerifyNoDownload();
        }

        [Test]
        public void should_not_auto_install_from_stale_source_data()
        {
            GivenStoredPlugin(PluginState.Loaded);
            GivenDecision(PluginUpdateKind.Upgrade, true);

            Subject.Execute(new CheckPluginUpdatesCommand());

            VerifyNoDownload();
        }

        [Test]
        public void should_refresh_source_when_checking_for_updates()
        {
            GivenStoredPlugin(PluginState.Loaded);
            GivenDecision(PluginUpdateKind.None);

            Subject.Execute(new CheckPluginUpdatesCommand());

            _sourceInstance.Verify(s => s.GetLatestRelease(true), Times.Once());
        }

        [Test]
        public void should_never_auto_reinstall_missing_plugin()
        {
            GivenStoredPlugin(PluginState.Missing);
            GivenDecision(PluginUpdateKind.Upgrade);

            Subject.Execute(new CheckPluginUpdatesCommand());

            VerifyNoDownload();
        }

        [Test]
        public void should_not_update_when_auto_update_is_disabled()
        {
            GivenStoredPlugin(PluginState.Loaded, false);
            GivenDecision(PluginUpdateKind.Upgrade);

            Subject.Execute(new CheckPluginUpdatesCommand());

            VerifyNoDownload();
        }

        [TestCase(PluginState.FailedToLoad)]
        [TestCase(PluginState.Missing)]
        public void should_reinstall_plugin_by_id_from_its_source(PluginState state)
        {
            GivenStoredPlugin(state);

            Subject.Execute(new InstallPluginCommand { PluginId = 5, Restart = false });
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(NewAssembly);
        }

        [Test]
        public void should_not_reinstall_plugin_without_known_source()
        {
            var definition = GivenStoredPlugin(PluginState.Missing);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetSource(definition)).Returns((PluginSourceDefinition)null);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { PluginId = 5, Restart = false }));
        }

        [Test]
        public void should_not_install_from_unreachable_source()
        {
            GivenInstalled();
            GivenDecision(PluginUpdateKind.Upgrade, true);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));

            VerifyNoDownload();
        }

        [Test]
        public void should_write_receipt_of_installed_release()
        {
            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            Activate();

            var installed = Mocker.Resolve<IPluginFolderService>().GetActive("owner", "Repo");

            installed.MatchesReceipt.Should().BeTrue();
            installed.Receipt.ArtifactKey.Should().Be("a1");
            installed.Receipt.SourceKey.Should().Be("github/owner/repo");
            installed.Receipt.PackageSha256.Should().HaveLength(64);
            installed.Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_keep_last_running_version_as_previous_when_installing_twice_before_restart()
        {
            GivenInstalled();

            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(NewAssembly);
            File.ReadAllBytes(Path.Combine(_appData, "plugins", ".previous", "owner", "Repo", "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
        }

        [Test]
        public void should_cancel_pending_install_when_uninstalling_before_restart()
        {
            Mocker.GetMock<IPluginService>().Setup(s => s.FindDefinition(5)).Returns(new PluginDefinition { Id = 5, Owner = "owner", Name = "Repo" });

            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            Subject.Execute(new UninstallPluginCommand { PluginId = 5, Restart = false });
            Activate();

            Directory.Exists(_destination).Should().BeFalse();
        }

        [Test]
        public void should_roll_back_to_previous_version()
        {
            GivenInstalled();
            GivenStoredPlugin(PluginState.Loaded);

            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            Activate();

            Subject.Execute(new RollbackPluginCommand { PluginId = 5 });
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            Mocker.Resolve<IPluginFolderService>().GetActive("owner", "Repo").Rejected.Should().Contain("a1");
            VerifyRestarts(1);
        }

        [Test]
        public void should_write_rollback_reason_to_restored_version()
        {
            GivenInstalled();
            GivenStoredPlugin(PluginState.Loaded);
            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            Activate();

            Subject.Execute(new RollbackPluginCommand { PluginId = 5, Reason = "failed to load" });
            Activate();

            Mocker.Resolve<IPluginFolderService>().GetActive("owner", "Repo").Receipt.RollbackReason.Should().Be("failed to load");
        }

        [Test]
        public void should_roll_back_automatically_despite_pending_change()
        {
            GivenInstalled();
            GivenStoredPlugin(PluginState.Loaded);
            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            Activate();
            Subject.Execute(new UninstallPluginCommand { PluginId = 5, Restart = false });

            Subject.Execute(new RollbackPluginCommand { PluginId = 5, Reason = "failed to load" });
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            VerifyRestarts(1);
        }

        [Test]
        public void should_restart_after_failed_automatic_rollback()
        {
            GivenStoredPlugin(PluginState.Loaded);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RollbackPluginCommand { PluginId = 5, Reason = "failed to load" }));

            VerifyRestarts(1);
        }

        [Test]
        public void should_fail_rollback_without_previous_version()
        {
            GivenStoredPlugin(PluginState.Loaded);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RollbackPluginCommand { PluginId = 5 }));
        }

        [Test]
        public void should_keep_new_source_when_only_cleanup_after_publishing_fails()
        {
            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });
            var sourceId = GivenStoredSource(4);
            File.WriteAllText(Path.Combine(_appData, "plugins", PluginActivator.TrashFolder), "blocks cleanup");

            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });

            Directory.Exists(Path.Combine(_appData, "plugins", PluginActivator.PendingFolder, "owner", "Repo")).Should().BeTrue();
            sourceId().Should().Be(7);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_restore_missing_source_when_publishing_install_fails()
        {
            GivenInstalled();
            var sourceId = GivenStoredSource(null);
            File.WriteAllText(Path.Combine(_appData, "plugins", PluginActivator.PendingFolder), "blocks publication");

            Assert.Catch<IOException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));

            sourceId().Should().BeNull();
        }

        [Test]
        public void should_restore_previous_source_when_publishing_install_fails()
        {
            Mocker.GetMock<IPluginService>().Setup(s => s.SetSource("owner", "Repo", 7)).Returns(4);
            var pending = Path.Combine(_appData, "plugins", PluginActivator.PendingFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(pending));
            File.WriteAllText(pending, "blocks the pending folder");

            Assert.Catch<IOException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));

            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource("owner", "Repo", 4), Times.Once());
            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource("owner", "Repo", 7), Times.Once());
        }

        [Test]
        public void should_cancel_pending_update_instead_of_rolling_back_two_versions()
        {
            GivenInstalled();
            GivenStoredPlugin(PluginState.Loaded);
            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });

            Subject.Execute(new RollbackPluginCommand { PluginId = 5 });
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            Directory.Exists(Path.Combine(_appData, "plugins", ".previous", "owner", "Repo")).Should().BeFalse();
            VerifyRestarts(0);
        }

        [TestCase("https://github.com/owner/Repo/tree/main")]
        [TestCase("https://github.com/owner/Repo/tree/Master")]
        public void should_reuse_default_branch_source_for_default_branch_url(string url)
        {
            _source.Settings = new GitHubPluginSourceSettings { RepositoryUrl = "https://github.com/owner/Repo" };

            Subject.Execute(new InstallPluginCommand { GithubUrl = url, Restart = false });

            Mocker.GetMock<IPluginSourceFactory>().Verify(f => f.Create(It.IsAny<PluginSourceDefinition>()), Times.Never());
        }

        [Test]
        public void should_report_unreachable_source_when_installing()
        {
            _sourceInstance.Setup(s => s.GetLatestRelease(It.IsAny<bool>())).Throws(new PluginSourceException("401 Unauthorized"));

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false })).Message.Should().Contain("401");
        }

        [Test]
        public void should_skip_auto_update_of_plugin_deleted_during_check()
        {
            GivenStoredPlugin(PluginState.Loaded);
            GivenDecision(PluginUpdateKind.Upgrade);
            Mocker.GetMock<IPluginService>().Setup(s => s.FindDefinition(5)).Returns((PluginDefinition)null);

            Subject.Execute(new CheckPluginUpdatesCommand());

            VerifyNoDownload();
        }
    }
}
