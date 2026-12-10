using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public interface IInterruptedWriteRecovery
    {
        void Recover(string folder, List<string> trackedPaths);
    }

    public class InterruptedWriteRecovery : IInterruptedWriteRecovery
    {
        private static readonly Regex UpgradeBackupFolderRegex = new Regex(@"^\.ocularr-upgrade-[0-9a-f]{32}$", RegexOptions.Compiled);
        private static readonly Regex PartialFileRegex = new Regex(@"\.[0-9a-f]{32}\.partial$", RegexOptions.Compiled);

        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public InterruptedWriteRecovery(IDiskProvider diskProvider, Logger logger)
        {
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public void Recover(string folder, List<string> trackedPaths)
        {
            foreach (var partial in _diskProvider.GetFiles(folder, false).Where(f => PartialFileRegex.IsMatch(f)))
            {
                if (_diskProvider.FileGetLastWrite(partial) < DateTime.UtcNow.AddHours(-1))
                {
                    _logger.Debug("Removing leftover partial file: {0}", partial);
                    _diskProvider.DeleteFile(partial);
                }
            }

            foreach (var subfolder in _diskProvider.GetDirectories(folder))
            {
                var name = Path.GetFileName(subfolder);

                if (UpgradeBackupFolderRegex.IsMatch(name))
                {
                    RestoreUpgradeBackup(subfolder, folder, trackedPaths);
                }
                else if (!name.StartsWith('.'))
                {
                    Recover(subfolder, trackedPaths);
                }
            }
        }

        private void RestoreUpgradeBackup(string backupFolder, string folder, List<string> trackedPaths)
        {
            foreach (var source in _diskProvider.GetFiles(backupFolder, false).Concat(_diskProvider.GetDirectories(backupFolder)).ToList())
            {
                var destination = Path.Combine(folder, Path.GetFileName(source));

                if (_diskProvider.MediaExists(destination) || !trackedPaths.Any(p => p.PathEquals(destination)))
                {
                    _logger.Warn("Keeping upgrade backup {0}, it was not restored to {1}", source, destination);
                    continue;
                }

                _logger.Info("Restoring interrupted upgrade backup to {0}", destination);

                if (_diskProvider.FolderExists(source))
                {
                    _diskProvider.MoveFolder(source, destination);
                }
                else
                {
                    _diskProvider.MoveFile(source, destination);
                }
            }

            if (_diskProvider.FolderEmpty(backupFolder))
            {
                _diskProvider.DeleteFolder(backupFolder, false);
            }
        }
    }
}
