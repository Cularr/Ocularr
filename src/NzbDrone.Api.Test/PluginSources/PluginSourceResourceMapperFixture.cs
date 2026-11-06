using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.PluginSources;

namespace NzbDrone.Api.Test.PluginSources
{
    [TestFixture]
    public class PluginSourceResourceMapperFixture : TestBase<PluginSourceResourceMapper>
    {
        private PluginSourceDefinition _source;
        private Mock<IPluginSource> _instance;

        [SetUp]
        public void Setup()
        {
            _instance = new Mock<IPluginSource>();
            _instance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("owner", "Repo"));

            _source = new PluginSourceDefinition { Id = 3, Name = "Repo", Implementation = _instance.Object.GetType().Name, ConfigContract = nameof(NullConfig), Settings = NullConfig.Instance };

            Mocker.GetMock<IPluginSourceFactory>().Setup(s => s.GetAvailableProviders()).Returns(new List<IPluginSource> { _instance.Object });
            Mocker.GetMock<IPluginSourceFactory>().Setup(s => s.GetInstance(_source)).Returns(_instance.Object);
        }

        [Test]
        public void should_show_plugin_of_source()
        {
            var resource = Subject.ToResource(_source);

            resource.PluginOwner.Should().Be("owner");
            resource.PluginName.Should().Be("Repo");
            resource.PluginId.Should().BeNull();
        }

        [Test]
        public void should_link_installed_plugin_of_source()
        {
            Mocker.GetMock<IPluginService>().Setup(s => s.FindDefinition("owner", "Repo")).Returns(new PluginDefinition { Id = 4, Owner = "owner", Name = "Repo" });

            Subject.ToResource(_source).PluginId.Should().Be(4);
        }

        [Test]
        public void should_leave_plugin_empty_when_source_implementation_is_not_loaded()
        {
            _source.Implementation = "UninstalledPluginSource";

            var resource = Subject.ToResource(_source);

            resource.PluginOwner.Should().BeNull();
            resource.PluginName.Should().BeNull();
            Mocker.GetMock<IPluginSourceFactory>().Verify(v => v.GetInstance(It.IsAny<PluginSourceDefinition>()), Times.Never());
        }

        [Test]
        public void should_log_warning_and_leave_plugin_empty_when_source_fails()
        {
            _instance.Setup(s => s.GetPluginKey()).Throws(new InvalidOperationException("bad settings"));

            var resource = Subject.ToResource(_source);

            resource.PluginOwner.Should().BeNull();
            resource.PluginName.Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
