using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins.Sources
{
    public interface IPluginSourceRepository : IProviderRepository<PluginSourceDefinition>
    {
    }

    public class PluginSourceRepository : ProviderRepository<PluginSourceDefinition>, IPluginSourceRepository
    {
        public PluginSourceRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }
    }
}
