using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;

namespace NzbDrone.Common.Composition
{
    public static class PluginActivator
    {
        public const string PendingFolder = ".pending";
        public const string BackupFolder = ".backup";
        public const string PreviousFolder = ".previous";
        public const string StagingFolder = ".staging";
        public const string ReplacedFolder = ".replaced";
        public const string TrashFolder = ".trash";
        public const string RemovedFolder = ".removed";
        public const string RemoveMarker = ".ocularr-remove";
        public const string LockFile = ".ocularr.lock";

        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(PluginActivator));
        private static readonly HashSet<string> Activated = new(StringComparer.OrdinalIgnoreCase);

        public static bool WasActivated(string owner, string name)
        {
            lock (Activated)
            {
                return Activated.Contains(name);
            }
        }

        public static void ActivatePending(string pluginFolder)
        {
            FileStream folderLock;
            List<PluginOperation> operations;

            lock (Activated)
            {
                Activated.Clear();
            }

            try
            {
                Directory.CreateDirectory(pluginFolder);
                folderLock = new FileStream(Path.Combine(pluginFolder, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Logger.Warn(ex, "Unable to lock plugin folder, not applying pending plugin changes");
                return;
            }

            using (folderLock)
            {
                try
                {
                    EmptyTrash(pluginFolder);
                    operations = GetOperations(pluginFolder).ToList();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Logger.Error(ex, "Unable to read pending plugin changes, trying again on next start");
                    return;
                }

                foreach (var (owner, name) in operations)
                {
                    try
                    {
                        Activate(pluginFolder, owner, name);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "Unable to apply pending change of plugin {0}/{1}, trying again on next start", owner, name);
                    }
                }

                RemoveEmptyFolders(pluginFolder);
            }
        }

        public static void Activate(string pluginFolder, string owner, string name)
        {
            var active = Path.Combine(pluginFolder, owner, name);
            var pending = Path.Combine(pluginFolder, PendingFolder, owner, name);
            var replaced = Path.Combine(pluginFolder, ReplacedFolder, owner, name);
            var backup = Path.Combine(pluginFolder, BackupFolder, owner, name);
            var previous = Path.Combine(pluginFolder, PreviousFolder, owner, name);

            if (Directory.Exists(replaced))
            {
                if (Directory.Exists(pending))
                {
                    Discard(pluginFolder, replaced);
                }
                else
                {
                    Move(pluginFolder, replaced, pending);
                }
            }

            if (Directory.Exists(backup) && Directory.Exists(active))
            {
                KeepAsPrevious(pluginFolder, backup, previous);
            }

            if (Directory.Exists(pending))
            {
                if (Directory.Exists(active))
                {
                    Move(pluginFolder, active, backup);
                }

                if (File.Exists(Path.Combine(pending, RemoveMarker)))
                {
                    Directory.CreateDirectory(Path.Combine(pluginFolder, RemovedFolder, owner, name));
                    Discard(pluginFolder, pending);
                    Logger.Info("Removed plugin {0}/{1}", owner, name);
                }
                else
                {
                    try
                    {
                        Move(pluginFolder, pending, active);
                    }
                    catch when (Directory.Exists(backup) && !Directory.Exists(active))
                    {
                        Move(pluginFolder, backup, active);
                        throw;
                    }

                    lock (Activated)
                    {
                        Activated.Add(name);
                    }

                    Logger.Info("Activated new version of plugin {0}/{1}", owner, name);
                }
            }

            if (!Directory.Exists(backup))
            {
                return;
            }

            if (Directory.Exists(active))
            {
                KeepAsPrevious(pluginFolder, backup, previous);
            }
            else
            {
                if (Directory.Exists(previous))
                {
                    Discard(pluginFolder, previous);
                }

                Discard(pluginFolder, backup);
            }
        }

        public static void ReplacePending(string pluginFolder, string owner, string name, string stagingFolder)
        {
            var pending = Path.Combine(pluginFolder, PendingFolder, owner, name);
            var replaced = Path.Combine(pluginFolder, ReplacedFolder, owner, name);

            if (Directory.Exists(replaced))
            {
                if (Directory.Exists(pending))
                {
                    Discard(pluginFolder, replaced);
                }
                else
                {
                    Move(pluginFolder, replaced, pending);
                }
            }

            if (Directory.Exists(pending))
            {
                Move(pluginFolder, pending, replaced);
            }

            try
            {
                Move(pluginFolder, stagingFolder, pending);
            }
            catch
            {
                if (Directory.Exists(replaced) && !Directory.Exists(pending))
                {
                    Move(pluginFolder, replaced, pending);
                }

                throw;
            }

            try
            {
                if (Directory.Exists(replaced))
                {
                    Discard(pluginFolder, replaced);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Logger.Warn(ex, "Unable to clean up replaced change of plugin {0}/{1}, cleaning up on next start", owner, name);
            }
        }

        private static void KeepAsPrevious(string pluginFolder, string backup, string previous)
        {
            if (Directory.Exists(previous))
            {
                Discard(pluginFolder, previous);
            }

            Move(pluginFolder, backup, previous);
        }

        public static void Discard(string pluginFolder, string folder)
        {
            var trash = Path.Combine(pluginFolder, TrashFolder, Guid.NewGuid().ToString("N"));

            Move(pluginFolder, folder, trash);

            try
            {
                Directory.Delete(trash, true);
                RemoveEmptyParents(pluginFolder, trash);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Logger.Debug(ex, "Unable to delete {0}, deleting it on next start", trash);
            }
        }

        private static void EmptyTrash(string pluginFolder)
        {
            foreach (var folder in new[] { TrashFolder, StagingFolder }.Select(f => Path.Combine(pluginFolder, f)))
            {
                try
                {
                    if (Directory.Exists(folder))
                    {
                        Directory.Delete(folder, true);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Logger.Debug(ex, "Unable to empty {0}", folder);
                }
            }
        }

        private static void RemoveEmptyFolders(string pluginFolder)
        {
            try
            {
                foreach (var folder in Directory.GetDirectories(pluginFolder).Where(f => Path.GetFileName(f) != RemovedFolder))
                {
                    foreach (var child in Directory.GetDirectories(folder))
                    {
                        DeleteIfEmpty(child);
                    }

                    DeleteIfEmpty(folder);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Logger.Debug(ex, "Unable to remove empty folders in {0}", pluginFolder);
            }
        }

        private static void DeleteIfEmpty(string folder)
        {
            if (Directory.EnumerateFileSystemEntries(folder).Empty())
            {
                Directory.Delete(folder);
            }
        }

        private static IEnumerable<PluginOperation> GetOperations(string pluginFolder)
        {
            return new[] { PendingFolder, ReplacedFolder, BackupFolder }
                .Select(f => Path.Combine(pluginFolder, f))
                .Where(Directory.Exists)
                .SelectMany(Directory.GetDirectories)
                .SelectMany(owner => Directory.GetDirectories(owner).Select(name => new PluginOperation(Path.GetFileName(owner), Path.GetFileName(name))))
                .Distinct()
                .ToList();
        }

        private static void Move(string pluginFolder, string source, string destination)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            Directory.Move(source, destination);
            RemoveEmptyParents(pluginFolder, source);
        }

        private static void RemoveEmptyParents(string pluginFolder, string folder)
        {
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(pluginFolder));
            var parent = Path.GetDirectoryName(Path.GetFullPath(folder));

            while (parent != null && parent.Length > root.Length && parent.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                try
                {
                    Directory.Delete(parent);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    return;
                }

                parent = Path.GetDirectoryName(parent);
            }
        }

        private readonly record struct PluginOperation(string Owner, string Name);
    }
}
