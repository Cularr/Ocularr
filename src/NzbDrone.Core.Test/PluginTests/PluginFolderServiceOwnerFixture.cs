using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginFolderServiceOwnerFixture : CoreTest<PluginFolderService>
    {
        private string _folder;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenRealDisk();
            Mocker.SetConstant<IPluginSettingsStore>(Mocker.Resolve<PluginSettingsStore>());
            Mocker.SetConstant<IPluginSourceMatcher>(Mocker.Resolve<PluginSourceMatcher>());
            Mocker.SetConstant<IPluginFolderReader>(Mocker.Resolve<PluginFolderReader>());
            var appData = Path.Combine(TempFolder, "appdata");
            _folder = Path.Combine(appData, "plugins", "Owner", "Name");
            Directory.CreateDirectory(_folder);

            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.AppDataFolder).Returns(appData);
        }

        private void GivenActive(string owner, string version, string rollbackReason = null)
        {
            var staging = Subject.CreateStagingFolder(owner, "name");
            Directory.CreateDirectory(staging);
            File.WriteAllText(Path.Combine(staging, "Ocularr.Plugin.Name.dll"), version);
            Subject.WriteReceipt(staging, new PluginReceipt { Version = version, ArtifactKey = version, RollbackReason = rollbackReason });
            Subject.CommitPending(owner, "name", staging);
            PluginActivator.ActivatePending(Subject.PluginFolder);
        }

        [Test]
        public void should_find_installed_plugin_by_name_for_any_owner()
        {
            Subject.FindInstalledFolder("alice", "name").Should().Be(_folder);
            Subject.GetFolderKey("alice", "Name").Should().Be(new PluginKey("Owner", "Name"));
        }

        [Test]
        public void should_install_other_owner_into_existing_folder()
        {
            GivenActive("owner", "1.0.0");
            GivenActive("alice", "2.0.0");

            Directory.Exists(Path.Combine(Subject.PluginFolder, "alice")).Should().BeFalse();
            Subject.GetActive("owner", "name").Receipt.Version.Should().Be("2.0.0");
            Subject.CanRollback("alice", "name").Should().BeTrue();
        }

        [Test]
        public void should_name_folder_that_already_has_the_plugin_assembly()
        {
            Mocker.SetConstant(Mocker.GetMock<IPluginPackageService>().Object);
            var other = Path.Combine(Subject.PluginFolder, "Owner", "Other");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "Ocularr.Plugin.Name.dll"), "1.0.0");
            var staging = Subject.CreateStagingFolder("owner", "name");
            Directory.CreateDirectory(staging);
            File.WriteAllText(Path.Combine(staging, "Ocularr.Plugin.Name.dll"), "2.0.0");
            Mocker.GetMock<IPluginPackageService>().Setup(s => s.ContainsPluginAssembly(staging)).Returns(true);
            Mocker.GetMock<IPluginPackageService>().Setup(s => s.GetPluginAssemblies(staging)).Returns(new[] { "Ocularr.Plugin.Name.dll" });

            Assert.Throws<CommandFailedException>(() => Subject.ValidateStaging(staging, "Owner/Name v2.0.0", "owner", "name"))
                  .Message.Should().Be($"Plugin is already installed in {other}");
        }

        [Test]
        public void should_keep_rollback_reason_on_manual_rollback()
        {
            GivenActive("owner", "1.0.0", "failed to load");
            GivenActive("owner", "2.0.0");

            Subject.QueueRollback("owner", "name");

            Subject.GetPending("owner", "name").Receipt.RollbackReason.Should().Be("failed to load");
        }
    }
}
