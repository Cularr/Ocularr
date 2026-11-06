using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class InstallPluginServiceFixture : CoreTest<InstallPluginService>
    {
        private string _appData;
        private string _destination;
        private PluginSourceDefinition _source;
        private Mock<IPluginSource> _sourceInstance;
        private string[] _packageFiles;

        private static readonly byte[] NewAssembly = File.ReadAllBytes(typeof(Mock).Assembly.Location);
        private static readonly byte[] OldAssembly = File.ReadAllBytes(typeof(Assert).Assembly.Location);

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IPluginSettingsStore>(Mocker.Resolve<PluginSettingsStore>());
            Mocker.SetConstant<IPluginSourceMatcher>(Mocker.Resolve<PluginSourceMatcher>());
            Mocker.SetConstant<IPluginFolderReader>(Mocker.Resolve<PluginFolderReader>());
            _appData = Path.Combine(TempFolder, "appdata");
            _destination = Path.Combine(_appData, "plugins", "owner", "Repo");
            _packageFiles = new[] { "Ocularr.Plugin.Repo.dll" };

            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.AppDataFolder).Returns(_appData);
            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.TempFolder).Returns(Path.Combine(TempFolder, "temp"));

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(d => d.EnsureFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(d => d.DeleteFolder(It.IsAny<string>(), true)).Callback<string, bool>((p, _) => Directory.Delete(p, true));
            disk.Setup(d => d.MoveFolder(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(Directory.Move);
            disk.Setup(d => d.GetDirectories(It.IsAny<string>())).Returns<string>(Directory.GetDirectories);
            disk.Setup(d => d.GetFiles(It.IsAny<string>(), false)).Returns<string, bool>((p, _) => Directory.GetFiles(p));

            Mocker.SetConstant<IPluginFolderService>(Mocker.Resolve<PluginFolderService>());
            Mocker.SetConstant<IPluginUpdateService>(Mocker.Resolve<PluginUpdateService>());

            _source = new PluginSourceDefinition { Id = 7, Name = "owner/Repo" };
            _sourceInstance = new Mock<IPluginSource>();
            _sourceInstance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("owner", "Repo"));
            _sourceInstance.Setup(s => s.GetLatestRelease(It.IsAny<bool>())).Returns(new RemotePlugin { Owner = "owner", Name = "Repo", Version = new NuGetVersion(1, 0, 0), SourceKey = "github/owner/repo", ArtifactKey = "a1" });
            _sourceInstance.Setup(s => s.DownloadPackage(It.IsAny<RemotePlugin>(), It.IsAny<string>())).Callback<RemotePlugin, string>((_, f) => File.WriteAllText(f, "package"));
            _sourceInstance.Setup(s => s.ExtractPackage(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((_, d) =>
            {
                Directory.CreateDirectory(d);
                _packageFiles.ToList().ForEach(f => File.WriteAllBytes(Path.Combine(d, f), NewAssembly));
            });

            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.Find(7)).Returns(_source);
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.All()).Returns(() => new List<PluginSourceDefinition> { _source });
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.GetInstance(It.IsAny<PluginSourceDefinition>())).Returns(_sourceInstance.Object);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetInstalledPlugins()).Returns(new List<IPlugin>());
        }

        private void Activate()
        {
            PluginActivator.ActivatePending(Path.Combine(_appData, "plugins"));
        }

        private void GivenInstalled(string owner = "owner", string name = "Repo")
        {
            var folder = Path.Combine(_appData, "plugins", owner, name);
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "Ocularr.Plugin.Repo.dll"), OldAssembly);
        }

        [Test]
        public void should_install_from_source_and_restart()
        {
            Subject.Execute(new InstallPluginCommand { SourceId = 7 });

            Directory.Exists(_destination).Should().BeFalse();
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(NewAssembly);
            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource("owner", "Repo", 7), Times.Once());
            Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.IsAny<RestartCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        [Test]
        public void should_install_plugin_from_requested_source()
        {
            var definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", SourceId = 8 };

            Mocker.GetMock<IPluginService>().Setup(s => s.FindDefinition(1)).Returns(definition);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetSource(definition)).Returns(new PluginSourceDefinition { Id = 8, Name = "owner/Repo main" });

            Subject.Execute(new InstallPluginCommand { PluginId = 1, SourceId = 7, Restart = false });

            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource("owner", "Repo", 7), Times.Once());
        }

        [Test]
        public void should_not_restart_when_not_requested()
        {
            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });

            Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.IsAny<RestartCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [Test]
        [Platform(Exclude = "Win,MacOsX")]
        public void should_replace_existing_installation_regardless_of_casing()
        {
            GivenInstalled("OWNER", "repo");

            Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false });

            File.ReadAllBytes(Path.Combine(_appData, "plugins", "OWNER", "repo", "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            Activate();

            File.ReadAllBytes(Path.Combine(_appData, "plugins", "OWNER", "repo", "Ocularr.Plugin.Repo.dll")).Should().Equal(NewAssembly);
            File.ReadAllBytes(Path.Combine(_appData, "plugins", ".previous", "OWNER", "repo", "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            Directory.Exists(Path.Combine(_appData, "plugins", "owner")).Should().BeFalse();
            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource("OWNER", "repo", 7), Times.Once());
        }

        [Test]
        public void should_reject_package_without_plugin_assembly()
        {
            GivenInstalled();
            _packageFiles = new[] { "ocularr.plugin.Repo.dll" };

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
        }

        [Test]
        public void should_reject_plugin_dll_that_is_not_an_assembly_and_keep_existing()
        {
            GivenInstalled();
            _sourceInstance.Setup(s => s.ExtractPackage(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((_, d) =>
            {
                Directory.CreateDirectory(d);
                File.WriteAllText(Path.Combine(d, "Ocularr.Plugin.Repo.dll"), "not an assembly");
            });

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_keep_installation_when_saving_install_fails()
        {
            GivenInstalled();
            Mocker.GetMock<IPluginService>()
                  .Setup(s => s.SetSource(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Throws(new IOException("database is locked"));

            Assert.Throws<IOException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            Directory.Exists(Path.Combine(_appData, "plugins", ".previous", "owner", "Repo")).Should().BeFalse();
        }

        [Test]
        public void should_not_stage_new_installation_when_saving_first_install_fails()
        {
            Mocker.GetMock<IPluginService>()
                  .Setup(s => s.SetSource(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Throws(new IOException("database is locked"));

            Assert.Throws<IOException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));
            Activate();

            Directory.Exists(_destination).Should().BeFalse();
        }

        [Test]
        public void should_refuse_plugin_already_installed_from_another_source()
        {
            GivenInstalled("nuget", "Ocularr.Plugin.Repo");

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));
            Activate();

            Directory.Exists(_destination).Should().BeFalse();
            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_block_delete_until_running_install_finished()
        {
            GivenInstalled();

            var repository = new Mock<IPluginRepository>();
            repository.Setup(r => r.AllWithoutSettings()).Returns(new List<PluginDefinition> { new PluginDefinition { Id = 5, Owner = "owner", Name = "Repo" } });

            var pluginService = new PluginService(repository.Object,
                                                  Mocker.Resolve<IPluginSourceFactory>(),
                                                  Mocker.Resolve<IPluginFolderService>(),
                                                  Mock.Of<NzbDrone.Core.Messaging.Events.IEventAggregator>(),
                                                  Array.Empty<IPlugin>(),
                                                  new PluginSettingsStore(repository.Object, Mock.Of<NzbDrone.Core.Messaging.Events.IEventAggregator>(), TestLogger),
                                                  Mocker.Resolve<IPluginSourceMatcher>(),
                                                  TestLogger);

            using var extracting = new System.Threading.ManualResetEventSlim();
            using var release = new System.Threading.ManualResetEventSlim();

            _sourceInstance.Setup(s => s.ExtractPackage(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((_, d) =>
            {
                Directory.CreateDirectory(d);
                File.WriteAllBytes(Path.Combine(d, "Ocularr.Plugin.Repo.dll"), NewAssembly);
                extracting.Set();
                release.Wait(10000);
            });

            var install = System.Threading.Tasks.Task.Run(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));
            System.Threading.Tasks.Task delete;

            try
            {
                extracting.Wait(10000).Should().BeTrue();

                delete = System.Threading.Tasks.Task.Run(() => pluginService.Delete(5));

                delete.Wait(500).Should().BeFalse();
                repository.Verify(r => r.Delete(It.IsAny<int>()), Times.Never());
                File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
            }
            finally
            {
                release.Set();
            }

            install.Wait(10000).Should().BeTrue();
            delete.Wait(10000).Should().BeTrue();
            Activate();

            repository.Verify(r => r.Delete(5), Times.Once());
            Directory.Exists(_destination).Should().BeFalse();
        }

        [Test]
        public void should_keep_existing_installation_when_download_fails()
        {
            GivenInstalled();
            _sourceInstance.Setup(s => s.DownloadPackage(It.IsAny<RemotePlugin>(), It.IsAny<string>())).Throws(new IOException("network"));

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7, Restart = false }));
            Activate();

            File.ReadAllBytes(Path.Combine(_destination, "Ocularr.Plugin.Repo.dll")).Should().Equal(OldAssembly);
        }

        [Test]
        public void should_fail_when_no_release_is_found()
        {
            _sourceInstance.Setup(s => s.GetLatestRelease(It.IsAny<bool>())).Returns((RemotePlugin)null);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 7 }));
        }

        [Test]
        public void should_fail_for_unknown_source()
        {
            Assert.Throws<CommandFailedException>(() => Subject.Execute(new InstallPluginCommand { SourceId = 99 }));
        }

        [Test]
        public void should_add_github_source_for_url()
        {
            _source.Name = "other/Repo";
            _source.Settings = new GitHubPluginSourceSettings { RepositoryUrl = "https://github.com/other/Repo" };
            Mocker.GetMock<IPluginSourceFactory>()
                  .Setup(f => f.Create(It.IsAny<PluginSourceDefinition>()))
                  .Returns<PluginSourceDefinition>(d =>
                  {
                      d.Id = 8;
                      return d;
                  });

            Subject.Execute(new InstallPluginCommand { GithubUrl = "https://github.com/owner/Repo", Restart = false });

            Mocker.GetMock<IPluginSourceFactory>().Verify(f => f.Create(It.Is<PluginSourceDefinition>(d => IsGitHubSource(d))), Times.Once());
        }

        [Test]
        public void should_store_branch_of_url_in_branch_setting()
        {
            _source.Settings = new GitHubPluginSourceSettings { RepositoryUrl = "https://github.com/other/Repo" };
            Mocker.GetMock<IPluginSourceFactory>()
                  .Setup(f => f.Create(It.IsAny<PluginSourceDefinition>()))
                  .Returns<PluginSourceDefinition>(d =>
                  {
                      d.Id = 8;
                      return d;
                  });

            Subject.Execute(new InstallPluginCommand { GithubUrl = "https://github.com/owner/Repo/tree/feature-x", Restart = false });

            Mocker.GetMock<IPluginSourceFactory>().Verify(f => f.Create(It.Is<PluginSourceDefinition>(d => IsBranchSource(d))), Times.Once());
        }

        private static bool IsBranchSource(PluginSourceDefinition definition)
        {
            var settings = (GitHubPluginSourceSettings)definition.Settings;

            return definition.Name == "owner/Repo#feature-x" &&
                   settings.RepositoryUrl == "https://github.com/owner/Repo" &&
                   settings.Branch == "feature-x";
        }

        private static bool IsGitHubSource(PluginSourceDefinition definition)
        {
            return definition.Name == "owner/Repo" &&
                   definition.Implementation == nameof(GitHubPluginSource) &&
                   ((GitHubPluginSourceSettings)definition.Settings).RepositoryUrl == "https://github.com/owner/Repo";
        }

        [Test]
        public void should_reuse_existing_github_source_for_url()
        {
            _source.Settings = new GitHubPluginSourceSettings { RepositoryUrl = "https://github.com/OWNER/repo" };

            Subject.Execute(new InstallPluginCommand { GithubUrl = "https://github.com/owner/Repo", Restart = false });

            Mocker.GetMock<IPluginSourceFactory>().Verify(f => f.Create(It.IsAny<PluginSourceDefinition>()), Times.Never());
            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource("owner", "Repo", 7), Times.Once());
        }

        [Test]
        public void should_uninstall_by_plugin_id()
        {
            GivenInstalled("OWNER", "repo");
            Mocker.GetMock<IPluginService>().Setup(s => s.FindDefinition(5)).Returns(new PluginDefinition { Id = 5, Owner = "owner", Name = "Repo" });

            Subject.Execute(new UninstallPluginCommand { PluginId = 5, Restart = false });

            Directory.Exists(Path.Combine(_appData, "plugins", "OWNER", "repo")).Should().BeTrue();
            Activate();

            Directory.Exists(Path.Combine(_appData, "plugins", "OWNER", "repo")).Should().BeFalse();
            Directory.Exists(Path.Combine(_appData, "plugins", ".previous", "OWNER", "repo")).Should().BeFalse();
            Mocker.GetMock<IPluginService>().Verify(s => s.Remove("owner", "Repo", true), Times.Once());
        }

        private PluginDefinition GivenStoredPlugin(PluginState state, bool autoUpdate = true)
        {
            var definition = new PluginDefinition { Id = 5, Owner = "owner", Name = "Repo", SourceId = 7, AutoUpdate = autoUpdate };

            if (state != PluginState.Missing)
            {
                GivenInstalled();
            }

            Mocker.GetMock<IPluginService>().Setup(s => s.GetStoredDefinitions()).Returns(new List<PluginDefinition> { definition });
            Mocker.GetMock<IPluginService>().Setup(s => s.FindDefinition(5)).Returns(definition);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetState(definition)).Returns(state);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetSource(definition)).Returns(_source);

            return definition;
        }

        private RemotePlugin GivenDecision(PluginUpdateKind kind, bool stale = false)
        {
            var latest = new RemotePlugin { Owner = "owner", Name = "Repo", Version = new NuGetVersion(1, 1, 0), SourceKey = "github/owner/repo", ArtifactKey = "a2", IsStale = stale };

            _sourceInstance.Setup(s => s.GetLatestRelease(It.IsAny<bool>())).Returns(latest);
            _sourceInstance.Setup(s => s.Evaluate(It.IsAny<InstalledPlugin>(), latest)).Returns(new PluginUpdateDecision(kind, latest, kind.ToString()));

            return latest;
        }

        private void VerifyRestarts(int times)
        {
            Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.IsAny<RestartCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Exactly(times));
        }

        private void VerifyNoDownload()
        {
            _sourceInstance.Verify(s => s.DownloadPackage(It.IsAny<RemotePlugin>(), It.IsAny<string>()), Times.Never());
            VerifyRestarts(0);
        }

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

        private Func<int?> GivenStoredSource(int? sourceId)
        {
            Mocker.GetMock<IPluginService>().Setup(s => s.SetSource("owner", "Repo", It.IsAny<int?>())).Returns<string, string, int?>((_, _, id) =>
            {
                var previous = sourceId;
                sourceId = id;
                return previous;
            });

            return () => sourceId;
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
