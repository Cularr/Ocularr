using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.ThingiProvider;
using Ocularr.Api.V1.PluginSources;

namespace NzbDrone.Api.Test.PluginSources
{
    [TestFixture]
    public class PluginSourceResourceMapperFixture
    {
        private PluginSourceDefinition _source;
        private Mock<IPluginSourceFactory> _sourceFactory;
        private Mock<IPluginService> _pluginService;

        [SetUp]
        public void Setup()
        {
            _source = new PluginSourceDefinition { Id = 3, Name = "Repo", Implementation = "GitHubPluginSource", ConfigContract = nameof(NullConfig), Settings = NullConfig.Instance };

            var instance = new Mock<IPluginSource>();
            instance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("owner", "Repo"));

            _sourceFactory = new Mock<IPluginSourceFactory>();
            _sourceFactory.Setup(s => s.GetInstance(_source)).Returns(instance.Object);

            _pluginService = new Mock<IPluginService>();
        }

        [Test]
        public void should_show_plugin_of_source()
        {
            var resource = new PluginSourceResourceMapper(_sourceFactory.Object, _pluginService.Object).ToResource(_source);

            resource.PluginOwner.Should().Be("owner");
            resource.PluginName.Should().Be("Repo");
            resource.PluginId.Should().BeNull();
        }

        [Test]
        public void should_link_installed_plugin_of_source()
        {
            _pluginService.Setup(s => s.FindDefinition("owner", "Repo")).Returns(new PluginDefinition { Id = 4, Owner = "owner", Name = "Repo" });

            var resource = new PluginSourceResourceMapper(_sourceFactory.Object, _pluginService.Object).ToResource(_source);

            resource.PluginId.Should().Be(4);
        }

        [Test]
        public void should_leave_plugin_empty_when_source_names_none()
        {
            _sourceFactory.Setup(s => s.GetInstance(_source)).Throws(new global::System.InvalidOperationException("bad settings"));

            var resource = new PluginSourceResourceMapper(_sourceFactory.Object, _pluginService.Object).ToResource(_source);

            resource.PluginOwner.Should().BeNull();
            resource.PluginName.Should().BeNull();
        }
    }
}
