using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Notifications
{
    public static class MediaServerPathMapper
    {
        public static string Map(string path, string mapFrom, string mapTo)
        {
            var mappedPath = new OsPath(path);

            if (mapTo.IsNotNullOrWhiteSpace())
            {
                mappedPath = new OsPath(mapTo) + (mappedPath - new OsPath(mapFrom));
            }

            return mappedPath.ToString();
        }
    }
}
