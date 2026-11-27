using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications
{
    public interface IVolumeFolderSeriesNotification : INotification
    {
        List<Series> GetVolumeFolderSeries(IEnumerable<Series> series);
    }
}
