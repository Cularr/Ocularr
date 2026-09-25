using System;
using System.Collections.Generic;
using NLog;
using NzbDrone.Core.Download.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Aggregation
{
    public interface IRemoteChapterAggregationService
    {
        RemoteChapter Augment(RemoteChapter remoteChapter);
    }

    public class RemoteChapterAggregationService : IRemoteChapterAggregationService
    {
        private readonly IEnumerable<IAggregateRemoteChapter> _augmenters;
        private readonly Logger _logger;

        public RemoteChapterAggregationService(IEnumerable<IAggregateRemoteChapter> augmenters,
                                  Logger logger)
        {
            _augmenters = augmenters;
            _logger = logger;
        }

        public RemoteChapter Augment(RemoteChapter remoteChapter)
        {
            if (remoteChapter == null)
            {
                return null;
            }

            foreach (var augmenter in _augmenters)
            {
                try
                {
                    augmenter.Aggregate(remoteChapter);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, ex.Message);
                }
            }

            return remoteChapter;
        }
    }
}
