using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Aggregation.Aggregators
{
    public interface IAggregateRemoteWork
    {
        RemoteWork Aggregate(RemoteWork remoteWork);
    }
}
