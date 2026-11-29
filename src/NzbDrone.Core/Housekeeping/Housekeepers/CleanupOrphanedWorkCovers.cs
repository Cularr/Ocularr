using System.IO;
using System.Linq;
using Dapper;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedWorkCovers : IHousekeepingTask
    {
        private readonly IMainDatabase _database;
        private readonly IDiskProvider _diskProvider;
        private readonly IAppFolderInfo _appFolderInfo;

        public CleanupOrphanedWorkCovers(IMainDatabase database, IDiskProvider diskProvider, IAppFolderInfo appFolderInfo)
        {
            _database = database;
            _diskProvider = diskProvider;
            _appFolderInfo = appFolderInfo;
        }

        public void Clean()
        {
            var root = Path.Combine(_appFolderInfo.GetMediaCoverPath(), "works");

            if (!_diskProvider.FolderExists(root))
            {
                return;
            }

            using var mapper = _database.OpenConnection();
            var workIds = mapper.Query<int>(@"SELECT ""Id"" FROM ""Works""").Select(id => id.ToString()).ToHashSet();

            foreach (var folder in _diskProvider.GetDirectories(root))
            {
                if (!workIds.Contains(Path.GetFileName(folder)))
                {
                    _diskProvider.DeleteFolder(folder, true);
                }
            }
        }
    }
}
