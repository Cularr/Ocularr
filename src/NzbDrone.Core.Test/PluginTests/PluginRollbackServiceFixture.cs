using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginRollbackServiceFixture : CoreTest<PluginRollbackService>
    {
        private PluginDefinition _definition;
        private InstalledPlugin _active;

        [SetUp]
        public void Setup()
        {
            _definition = new PluginDefinition { Id = 1, Owner = "owner", Name = "Repo" };
            _active = new InstalledPlugin { FileVersion = NuGetVersion.Parse("2.0.0"), Receipt = new PluginReceipt() };

            Mocker.GetMock<IPluginService>().Setup(s => s.GetStoredDefinitions()).Returns(new System.Collections.Generic.List<PluginDefinition> { _definition });
            Mocker.GetMock<IPluginService>().Setup(s => s.GetState(_definition)).Returns(PluginState.FailedToLoad);
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.WasActivated("owner", "Repo")).Returns(true);
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.CanRollback("owner", "Repo")).Returns(true);
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.GetActive("owner", "Repo")).Returns(() => _active);
        }

        private void GivenLoaded(bool unreadableSettings)
        {
            var plugin = Mock.Of<IPlugin>();

            Mocker.GetMock<IPluginService>().Setup(s => s.GetState(_definition)).Returns(PluginState.Loaded);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetPlugin(1)).Returns(plugin);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetDefinition(plugin)).Returns(_definition);
            Mocker.GetMock<IPluginService>().Setup(s => s.HasUnreadableSettings(_definition)).Returns(unreadableSettings);
        }

        private void VerifyRollback(Times times, string reason = null)
        {
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(q => q.Push(It.Is<RollbackPluginCommand>(c => c.PluginId == 1 && (reason == null || c.Reason.Contains(reason))), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), times);
        }

        [Test]
        public void should_roll_back_new_version_that_failed_to_load()
        {
            Subject.Handle(new ApplicationStartedEvent());

            VerifyRollback(Times.Once(), "2.0.0");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_roll_back_new_version_that_cannot_read_settings()
        {
            GivenLoaded(true);

            Subject.Handle(new ApplicationStartedEvent());

            VerifyRollback(Times.Once(), "2.0.0");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_new_version_that_loads_with_its_settings()
        {
            GivenLoaded(false);

            Subject.Handle(new ApplicationStartedEvent());

            VerifyRollback(Times.Never());
        }

        [Test]
        public void should_not_roll_back_version_activated_before_this_start()
        {
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.WasActivated("owner", "Repo")).Returns(false);

            Subject.Handle(new ApplicationStartedEvent());

            VerifyRollback(Times.Never());
        }

        [Test]
        public void should_not_roll_back_version_restored_by_rollback()
        {
            _active.Receipt.RollbackReason = "failed to load";

            Subject.Handle(new ApplicationStartedEvent());

            VerifyRollback(Times.Never());
        }

        [Test]
        public void should_not_roll_back_without_previous_version()
        {
            Mocker.GetMock<IPluginFolderService>().Setup(f => f.CanRollback("owner", "Repo")).Returns(false);

            Subject.Handle(new ApplicationStartedEvent());

            VerifyRollback(Times.Never());
        }
    }
}
