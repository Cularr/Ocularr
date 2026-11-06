using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Composition;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Plugins
{
    public class PluginFolderService : IPluginFolderService
    {
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly object _stateLock = new();
        private readonly IPluginFolderReader _reader;

        public PluginFolderService(IAppFolderInfo appFolderInfo, IPluginFolderReader reader)
        {
            _appFolderInfo = appFolderInfo;
            _reader = reader;
        }

        public object SyncRoot { get; } = new();

        public string PluginFolder => _appFolderInfo.GetPluginPath();

        public string FindInstalledFolder(string owner, string name)
        {
            return FindFolder(PluginFolder, owner, name);
        }

        public PluginKey GetFolderKey(string owner, string name)
        {
            var folder = FindInstalledFolder(owner, name) ?? FindFolder(Path.Combine(PluginFolder, PluginActivator.PendingFolder), owner, name);

            if (folder != null)
            {
                return new PluginKey(Path.GetFileName(Path.GetDirectoryName(folder)), Path.GetFileName(folder));
            }

            var ownerFolder = FindChild(PluginFolder, owner) ?? FindChild(Path.Combine(PluginFolder, PluginActivator.PendingFolder), owner);

            return new PluginKey(ownerFolder != null ? Path.GetFileName(ownerFolder) : owner, name);
        }

        public InstalledPlugin GetActive(string owner, string name)
        {
            lock (_stateLock)
            {
                return ReadActive(owner, name);
            }
        }

        public InstalledPlugin GetPending(string owner, string name)
        {
            lock (_stateLock)
            {
                return ReadPending(owner, name);
            }
        }

        public InstalledPlugin GetInstalled(string owner, string name)
        {
            lock (_stateLock)
            {
                return HasPendingRemoval(owner, name) ? null : ReadPending(owner, name) ?? ReadActive(owner, name);
            }
        }

        public PluginFolderState GetState(string owner, string name)
        {
            lock (_stateLock)
            {
                return new PluginFolderState
                {
                    Active = ReadActive(owner, name),
                    Pending = ReadPending(owner, name),
                    Previous = ReadPrevious(owner, name),
                    PendingRemoval = HasPendingRemoval(owner, name),
                    CanRollback = CanRollbackUnlocked(owner, name)
                };
            }
        }

        public bool IsPendingRemoval(string owner, string name)
        {
            lock (_stateLock)
            {
                return HasPendingRemoval(owner, name);
            }
        }

        public bool CanRollback(string owner, string name)
        {
            lock (_stateLock)
            {
                return CanRollbackUnlocked(owner, name);
            }
        }

        public bool WasActivated(string owner, string name)
        {
            return PluginActivator.WasActivated(owner, name);
        }

        public string CreateStagingFolder(string owner, string name)
        {
            var (folderOwner, folderName) = GetFolderKey(owner, name);
            var staging = Path.Combine(PluginFolder, PluginActivator.StagingFolder, folderOwner, folderName);

            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, true);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(staging));

            return staging;
        }

        public void WriteReceipt(string folder, PluginReceipt receipt)
        {
            _reader.WriteReceipt(folder, receipt);
        }

        public void CommitPending(string owner, string name, string stagingFolder)
        {
            lock (_stateLock)
            {
                var (folderOwner, folderName) = GetFolderKey(owner, name);

                if (FindPendingFolder(owner, name) is { } existing)
                {
                    folderOwner = Path.GetFileName(Path.GetDirectoryName(existing));
                    folderName = Path.GetFileName(existing);
                }

                PluginActivator.ReplacePending(PluginFolder, folderOwner, folderName, stagingFolder);
            }
        }

        public void QueueRemoval(string owner, string name)
        {
            var staging = CreateStagingFolder(owner, name);

            Directory.CreateDirectory(staging);
            File.WriteAllText(Path.Combine(staging, PluginActivator.RemoveMarker), string.Empty);

            CommitPending(owner, name, staging);
        }

        public void QueueRollback(string owner, string name, string reason = null)
        {
            var previous = FindFolder(Path.Combine(PluginFolder, PluginActivator.PreviousFolder), owner, name) ??
                           throw new InvalidOperationException($"Plugin {owner}/{name} has no previous version");

            var active = GetActive(owner, name);
            var pending = GetPending(owner, name);
            var staging = CreateStagingFolder(owner, name);

            CopyFolder(previous, staging);

            foreach (var assembly in Sources.PluginPackage.GetPluginAssemblies(staging))
            {
                if (FindFolderWithAssembly(assembly, owner, name) is { } duplicate)
                {
                    PluginActivator.Discard(PluginFolder, staging);
                    throw new InvalidOperationException($"{assembly} of the previous version is now installed in {duplicate}, uninstall that plugin first");
                }
            }

            var receipt = _reader.ReadReceipt(staging);
            var matches = receipt != null && _reader.MatchesReceipt(staging, receipt);
            receipt ??= new PluginReceipt();

            receipt.Rejected = receipt.Rejected
                .Concat(active?.Rejected ?? Array.Empty<string>())
                .Concat(pending?.Rejected ?? Array.Empty<string>())
                .Append(active?.Receipt?.ArtifactKey)
                .Append(pending?.Receipt?.ArtifactKey)
                .Where(k => k != null)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            receipt.RollbackReason = reason ?? receipt.RollbackReason;

            if (matches)
            {
                WriteReceipt(staging, receipt);
            }
            else
            {
                _reader.WriteReceiptOnly(staging, receipt);
            }

            CommitPending(owner, name, staging);
        }

        public void CancelPending(string owner, string name)
        {
            lock (_stateLock)
            {
                DiscardAll(owner, name, PluginActivator.PendingFolder, PluginActivator.ReplacedFolder);
            }
        }

        public void Forget(string owner, string name)
        {
            lock (_stateLock)
            {
                DiscardAll(owner, name, PluginActivator.PendingFolder, PluginActivator.ReplacedFolder, PluginActivator.PreviousFolder);
            }
        }

        public string FindFolderWithAssembly(string assemblyName, string owner, string name)
        {
            return new[] { PluginFolder, Path.Combine(PluginFolder, PluginActivator.PendingFolder) }
                .Where(Directory.Exists)
                .SelectMany(root => Directory.GetDirectories(root).Where(o => !Path.GetFileName(o).StartsWith('.')))
                .SelectMany(Directory.GetDirectories)
                .Where(f => !Plugin.IsSameKey(new PluginKey(Path.GetFileName(Path.GetDirectoryName(f)), Path.GetFileName(f)), new PluginKey(owner, name)))
                .Where(f => !File.Exists(Path.Combine(f, PluginActivator.RemoveMarker)))
                .Where(f => !IsPendingRemoval(Path.GetFileName(Path.GetDirectoryName(f)), Path.GetFileName(f)))
                .FirstOrDefault(f => File.Exists(Path.Combine(f, assemblyName)));
        }

        public void DeleteFolder(string folder)
        {
            lock (_stateLock)
            {
                PluginActivator.Discard(PluginFolder, folder);
            }
        }

        public List<PluginKey> TakeRemovedPlugins()
        {
            lock (_stateLock)
            {
                var root = Path.Combine(PluginFolder, PluginActivator.RemovedFolder);

                if (!Directory.Exists(root))
                {
                    return new List<PluginKey>();
                }

                var removed = Directory.GetDirectories(root)
                    .SelectMany(o => Directory.GetDirectories(o).Select(n => new PluginKey(Path.GetFileName(o), Path.GetFileName(n))))
                    .ToList();

                PluginActivator.Discard(PluginFolder, root);

                return removed;
            }
        }

        private void DiscardAll(string owner, string name, params string[] roots)
        {
            foreach (var root in roots)
            {
                while (FindFolder(Path.Combine(PluginFolder, root), owner, name) is { } folder)
                {
                    PluginActivator.Discard(PluginFolder, folder);
                }
            }
        }

        private bool CanRollbackUnlocked(string owner, string name)
        {
            return FindPendingFolder(owner, name) != null ||
                   FindFolder(Path.Combine(PluginFolder, PluginActivator.PreviousFolder), owner, name) != null;
        }

        private InstalledPlugin ReadActive(string owner, string name)
        {
            var folder = FindInstalledFolder(owner, name);

            return folder == null ? null : _reader.Read(owner, name, folder, false);
        }

        private InstalledPlugin ReadPending(string owner, string name)
        {
            var folder = FindPendingFolder(owner, name);

            return folder == null || File.Exists(Path.Combine(folder, PluginActivator.RemoveMarker)) ? null : _reader.Read(owner, name, folder, true);
        }

        private InstalledPlugin ReadPrevious(string owner, string name)
        {
            var folder = FindFolder(Path.Combine(PluginFolder, PluginActivator.PreviousFolder), owner, name);

            return folder == null ? null : _reader.Read(owner, name, folder, false);
        }

        private bool HasPendingRemoval(string owner, string name)
        {
            var folder = FindPendingFolder(owner, name);

            return folder != null && File.Exists(Path.Combine(folder, PluginActivator.RemoveMarker));
        }

        private string FindPendingFolder(string owner, string name)
        {
            return FindFolder(Path.Combine(PluginFolder, PluginActivator.PendingFolder), owner, name);
        }

        private static string FindFolder(string root, string owner, string name)
        {
            if (!Directory.Exists(root))
            {
                return null;
            }

            return Directory.GetDirectories(root)
                .Where(d => !Path.GetFileName(d).StartsWith('.'))
                .OrderByDescending(d => Path.GetFileName(d).Equals(owner, StringComparison.OrdinalIgnoreCase))
                .ThenBy(d => d, StringComparer.Ordinal)
                .Select(d => FindChild(d, name))
                .FirstOrDefault(f => f != null);
        }

        private static string FindChild(string parent, string name)
        {
            if (!Directory.Exists(parent))
            {
                return null;
            }

            return Directory.GetDirectories(parent).FirstOrDefault(d => Path.GetFileName(d).Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private static void CopyFolder(string source, string destination)
        {
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(destination, Path.GetRelativePath(source, file));

                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target);
            }
        }
    }
}
