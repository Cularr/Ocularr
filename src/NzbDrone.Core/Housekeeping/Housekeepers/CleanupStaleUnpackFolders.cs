using System;
using System.IO;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupStaleUnpackFolders : IHousekeepingTask
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IAppFolderInfo _appFolderInfo;

        public CleanupStaleUnpackFolders(IDiskProvider diskProvider, IAppFolderInfo appFolderInfo)
        {
            _diskProvider = diskProvider;
            _appFolderInfo = appFolderInfo;
        }

        public void Clean()
        {
            var stagingRoot = Path.Combine(_appFolderInfo.TempFolder, ArchivePackExtractor.StagingRoot);

            if (!_diskProvider.FolderExists(stagingRoot))
            {
                return;
            }

            foreach (var folder in _diskProvider.GetDirectories(stagingRoot))
            {
                if (_diskProvider.FolderGetLastWrite(folder) < DateTime.UtcNow.AddDays(-1))
                {
                    _diskProvider.DeleteFolder(folder, true);
                }
            }
        }
    }
}
