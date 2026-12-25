using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class InstallPluginServiceFixture : InstallPluginServiceFixtureBase
    {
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
        public void should_request_restart_when_installing_directly()
        {
            Subject.Install(new InstallPluginCommand { SourceId = 7 });

            Mocker.GetMock<IPluginService>().Verify(s => s.SetSource("owner", "Repo", 7), Times.Once());
            VerifyRestarts(1);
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
    }
}
