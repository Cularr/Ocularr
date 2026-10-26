using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.ThingiProvider;
using Ocularr.Api.V1.System.Plugins;

namespace NzbDrone.Api.Test.System.Plugins
{
    [TestFixture]
    public class PluginControllerFixture
    {
        private PluginDefinition _definition;
        private Mock<IPluginService> _pluginService;
        private Mock<IPluginUpdateService> _updateService;

        [SetUp]
        public void Setup()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Plugin", Settings = NullConfig.Instance };
            _pluginService = new Mock<IPluginService>();
            _pluginService.Setup(s => s.GetInstalledPlugins()).Returns(new List<IPlugin>());
            _pluginService.Setup(s => s.GetStoredDefinitions()).Returns(new List<PluginDefinition> { _definition });
            _pluginService.Setup(s => s.FindDefinition(1)).Returns(_definition);
            _updateService = new Mock<IPluginUpdateService>();
        }

        private PluginResource GivenStatus(PluginUpdateStatus status)
        {
            status.Definition = _definition;
            _updateService.Setup(s => s.GetStatus(_definition, false)).Returns(status);

            return new PluginController(_pluginService.Object, _updateService.Object).GetPlugins().Single();
        }

        private static InstalledPlugin Installed(string version, bool receipt = true)
        {
            return new InstalledPlugin
            {
                Receipt = receipt ? new PluginReceipt { Version = version, Channel = "develop" } : null,
                MatchesReceipt = receipt,
                FileVersion = NuGetVersion.Parse(version)
            };
        }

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
    }
}
