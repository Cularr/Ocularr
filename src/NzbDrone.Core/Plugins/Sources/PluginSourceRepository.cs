using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins.Sources
{
    public interface IPluginSourceRepository : IProviderRepository<PluginSourceDefinition>
    {
        void UpdateSettings(PluginSourceDefinition model);
    }

    public class PluginSourceRepository : ProviderRepository<PluginSourceDefinition>, IPluginSourceRepository
    {
        public PluginSourceRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public void UpdateSettings(PluginSourceDefinition model)
        {
            SetFields(model, m => m.Settings);
        }
    }
}
