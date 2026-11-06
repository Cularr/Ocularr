using FluentAssertions;
using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginUpdateServiceFixture : CoreTest<PluginUpdateService>
    {
        private PluginDefinition _definition;
        private PluginSourceDefinition _source;
        private Mock<IPluginSource> _sourceInstance;

        [SetUp]
        public void Setup()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo", SourceId = 7 };
            _source = new PluginSourceDefinition { Id = 7, Name = "owner/Repo" };
            _sourceInstance = new Mock<IPluginSource>();

            Mocker.GetMock<IPluginService>().Setup(s => s.GetSource(_definition)).Returns(_source);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetState(_definition)).Returns(PluginState.FailedToLoad);
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.GetInstance(_source)).Returns(_sourceInstance.Object);
            Mocker.GetMock<IPluginFolderService>()
                  .Setup(f => f.GetState("owner", "Repo"))
                  .Returns(new PluginFolderState { Active = new InstalledPlugin { FileVersion = NuGetVersion.Parse("1.0.0") } });
        }

        [Test]
        public void should_evaluate_plugin_that_failed_to_load()
        {
            var latest = new RemotePlugin { Version = NuGetVersion.Parse("2.0.0") };
            _sourceInstance.Setup(s => s.GetLatestRelease(true)).Returns(latest);
            _sourceInstance.Setup(s => s.Evaluate(It.IsAny<InstalledPlugin>(), latest)).Returns(new PluginUpdateDecision(PluginUpdateKind.Upgrade, latest, "Newer version"));

            var status = Subject.GetStatus(_definition, true);

            status.State.Should().Be(PluginState.FailedToLoad);
            status.Decision.Kind.Should().Be(PluginUpdateKind.Upgrade);
            status.Error.Should().BeNull();
        }

        [Test]
        public void should_report_source_error_instead_of_no_release()
        {
            _sourceInstance.Setup(s => s.GetLatestRelease(It.IsAny<bool>())).Throws(new PluginSourceException("api.github.com rate limit reached, try again later"));

            var status = Subject.GetStatus(_definition, true);

            status.Decision.Should().BeNull();
            status.Error.Should().Contain("rate limit");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_report_rollback_reason_of_active_version()
        {
            Mocker.GetMock<IPluginFolderService>()
                  .Setup(f => f.GetState("owner", "Repo"))
                  .Returns(new PluginFolderState { Active = new InstalledPlugin { Receipt = new PluginReceipt { RollbackReason = "failed to load" } } });

            Subject.GetStatus(_definition).RollbackReason.Should().Be("failed to load");
        }

        [Test]
        public void should_not_check_plugin_that_is_not_installed()
        {
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.GetState("owner", "Repo")).Returns(new PluginFolderState());

            Subject.GetStatus(_definition, true).Decision.Should().BeNull();

            _sourceInstance.Verify(s => s.GetLatestRelease(It.IsAny<bool>()), Times.Never());
        }
    }
}
