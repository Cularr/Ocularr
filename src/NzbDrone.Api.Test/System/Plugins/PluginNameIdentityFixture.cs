using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Plugins.Commands;
using Ocularr.Api.V1.System.Plugins;

namespace NzbDrone.Api.Test.System.Plugins
{
    [TestFixture]
    public class PluginNameIdentityFixture : PluginControllerFixtureBase
    {
        [Test]
        public void should_offer_one_template_for_same_named_plugins_of_different_owners()
        {
            _definition = new Core.Plugins.PluginDefinition { Id = 1, Owner = "nobody", Name = "Nothing", Settings = Core.ThingiProvider.NullConfig.Instance };
            GivenSource(1, "ocularr", "Repo");
            GivenSource(2, "alice", "Repo");
            GivenSource(3, "nuget", "Repo");

            var template = Subject.GetTemplates().Value.Should().ContainSingle().Subject;

            template.Fields.Single(f => f.Name == "pluginSource").SelectOptions.Select(o => o.Value).Should().Equal(1, 2, 3);
        }

        [Test]
        public void should_not_offer_template_for_installed_name_of_another_owner()
        {
            GivenInstalled("owner", "Plugin");
            GivenSource(4, "alice", "Plugin");

            Subject.GetTemplates().Value.Should().BeEmpty();
        }

        [Test]
        public void should_offer_sources_of_other_owners_for_installed_plugin()
        {
            GivenLoaded();
            GivenSource(2, "alice", "Plugin");
            GivenSource(3, "nuget", "Plugin");

            var resource = Subject.GetPlugins().Value.Single();

            resource.Fields.Single(f => f.Name == "pluginSource").SelectOptions.Select(o => o.Value).Should().Equal(1, 2, 3);
        }

        [Test]
        public void should_switch_installed_plugin_to_source_of_another_owner()
        {
            GivenLoaded();
            GivenSource(2, "alice", "Plugin");

            Subject.UpdatePlugin(1, new PluginResource { Id = 1, Fields = LimitFields(5, source: 2) });

            _installService.Verify(s => s.Install(It.Is<InstallPluginCommand>(c => c.SourceId == 2)), Times.Once());
            _queued.Should().ContainSingle().Which.Should().BeOfType<RestartCommand>();
        }

        [Test]
        public void should_show_owner_of_current_source()
        {
            GivenLoaded();
            _sourceKeys[1] = ("alice", "Plugin");

            Subject.GetPlugins().Value.Single().Owner.Should().Be("alice");
        }
    }
}
