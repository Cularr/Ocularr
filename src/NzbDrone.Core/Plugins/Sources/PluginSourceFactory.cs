using System;
using System.Collections.Generic;
using NLog;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins.Sources
{
    public interface IPluginSourceFactory : IProviderFactory<IPluginSource, PluginSourceDefinition>
    {
    }

    public class PluginSourceFactory : ProviderFactory<IPluginSource, PluginSourceDefinition>, IPluginSourceFactory
    {
        public PluginSourceFactory(IPluginSourceRepository providerRepository,
                                   IEnumerable<IPluginSource> providers,
                                   IServiceProvider container,
                                   IEventAggregator eventAggregator,
                                   Logger logger)
            : base(providerRepository, providers, container, eventAggregator, logger)
        {
        }
    }
}
