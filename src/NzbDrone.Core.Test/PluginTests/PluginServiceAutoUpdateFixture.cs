using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginServiceAutoUpdateFixture : CoreTest<PluginService>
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
            _sourceInstance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("gone", "Plugin"));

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
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Get(It.IsAny<int>())).Returns(() => _definition);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.Find(It.IsAny<int>())).Returns(() => _definition);
            Mocker.GetMock<IPluginRepository>().Setup(r => r.All()).Returns(() => new[] { _definition });
            Mocker.GetMock<IPluginRepository>().Setup(r => r.AllWithoutSettings()).Returns(() => _definition == null ? new List<PluginDefinition>() : new List<PluginDefinition> { _definition });
        }

        private void GivenStoredDefinition(int? sourceId)
        {
            _definition = new PluginDefinition { Id = 4, Owner = "gone", Name = "Plugin", ConfigContract = "GoneSettings", SourceId = sourceId };
        }

        [TestCase(null, false)]
        [TestCase(3, true)]
        public void should_only_enable_auto_update_for_plugin_with_source(int? sourceId, bool expected)
        {
            GivenStoredDefinition(sourceId);

            Subject.SetAutoUpdate(4, true);

            _definition.AutoUpdate.Should().Be(expected);
            Mocker.GetMock<IPluginRepository>().Verify(r => r.UpdateAutoUpdate(_definition), Times.Once());
        }

        [Test]
        public void should_not_enable_auto_update_when_updating_plugin_without_source()
        {
            Subject.GetDefinition(_plugin).SourceId.Should().BeNull();

            Subject.Update(new PluginDefinition
            {
                Id = 1,
                AutoUpdate = true,
                Settings = new TestPluginSettings { Limit = 10 }
            });

            _definition.AutoUpdate.Should().BeFalse();
        }
    }
}
