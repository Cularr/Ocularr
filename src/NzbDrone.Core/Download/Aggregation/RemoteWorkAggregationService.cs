using System;
using System.Collections.Generic;
using NLog;
using NzbDrone.Core.Download.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Aggregation
{
    public interface IRemoteWorkAggregationService
    {
        RemoteWork Augment(RemoteWork remoteWork);
    }

    public class RemoteWorkAggregationService : IRemoteWorkAggregationService
    {
        private readonly IEnumerable<IAggregateRemoteWork> _augmenters;
        private readonly Logger _logger;

        public RemoteWorkAggregationService(IEnumerable<IAggregateRemoteWork> augmenters,
                                  Logger logger)
        {
            _augmenters = augmenters;
            _logger = logger;
        }

        public RemoteWork Augment(RemoteWork remoteWork)
        {
            if (remoteWork == null)
            {
                return null;
            }

            foreach (var augmenter in _augmenters)
            {
                try
                {
                    augmenter.Aggregate(remoteWork);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, ex.Message);
                }
            }

            return remoteWork;
        }
    }
}
