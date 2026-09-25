using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Aggregation.Aggregators
{
    public interface IAggregateRemoteChapter
    {
        RemoteChapter Aggregate(RemoteChapter remoteChapter);
    }
}
