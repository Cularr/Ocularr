using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using NLog;
using NuGet.Versioning;
using NzbDrone.Common.Composition;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginFolderService
    {
        object SyncRoot { get; }
        string PluginFolder { get; }
        string FindInstalledFolder(string owner, string name);
        PluginKey GetFolderKey(string owner, string name);
        InstalledPlugin GetActive(string owner, string name);
        InstalledPlugin GetPending(string owner, string name);
        InstalledPlugin GetInstalled(string owner, string name);
        PluginFolderState GetState(string owner, string name);
        bool IsPendingRemoval(string owner, string name);
        bool CanRollback(string owner, string name);
        string CreateStagingFolder(string owner, string name);
        void WriteReceipt(string folder, PluginReceipt receipt);
        void CommitPending(string owner, string name, string stagingFolder);
        void QueueRemoval(string owner, string name);
        void QueueRollback(string owner, string name);
        void CancelPending(string owner, string name);
        void Forget(string owner, string name);
        List<PluginKey> TakeRemovedPlugins();
        string FindFolderWithAssembly(string assemblyName, string owner, string name);
        void DeleteFolder(string folder);
    }

    public class PluginFolderState
    {
        public InstalledPlugin Active { get; set; }
        public InstalledPlugin Pending { get; set; }
        public bool PendingRemoval { get; set; }
        public bool CanRollback { get; set; }
    }

    public class PluginFolderService : IPluginFolderService
    {
        private static readonly HashSet<string> RuntimeExtensions = new(StringComparer.OrdinalIgnoreCase) { ".dll", ".exe", ".so", ".dylib" };

        private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

        private readonly IAppFolderInfo _appFolderInfo;
        private readonly object _stateLock = new();
        private readonly ConcurrentDictionary<string, FileFingerprint> _hashes = new();
        private readonly Logger _logger;

        public PluginFolderService(IAppFolderInfo appFolderInfo, Logger logger)
        {
            _appFolderInfo = appFolderInfo;
            _logger = logger;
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
            receipt.Schema = PluginReceipt.CurrentSchema;
            receipt.Files = ComputeHashes(folder, null);

            var path = Path.Combine(folder, PluginReceipt.FileName);
            var temp = path + ".partial";

            File.WriteAllText(temp, JsonSerializer.Serialize(receipt, SerializerOptions));
            File.Move(temp, path, true);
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

        public void QueueRollback(string owner, string name)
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

            var receipt = ReadReceipt(staging);
            var matches = receipt != null && MatchesReceipt(staging, receipt);
            receipt ??= new PluginReceipt();

            receipt.Rejected = receipt.Rejected
                .Concat(active?.Rejected ?? Array.Empty<string>())
                .Concat(pending?.Rejected ?? Array.Empty<string>())
                .Append(active?.Receipt?.ArtifactKey)
                .Append(pending?.Receipt?.ArtifactKey)
                .Where(k => k != null)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (matches)
            {
                WriteReceipt(staging, receipt);
            }
            else
            {
                WriteReceiptOnly(staging, receipt);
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

            return folder == null ? null : Read(owner, name, folder, false);
        }

        private InstalledPlugin ReadPending(string owner, string name)
        {
            var folder = FindPendingFolder(owner, name);

            return folder == null || File.Exists(Path.Combine(folder, PluginActivator.RemoveMarker)) ? null : Read(owner, name, folder, true);
        }

        private bool HasPendingRemoval(string owner, string name)
        {
            var folder = FindPendingFolder(owner, name);

            return folder != null && File.Exists(Path.Combine(folder, PluginActivator.RemoveMarker));
        }

        private InstalledPlugin Read(string owner, string name, string folder, bool pending)
        {
            var receipt = ReadReceipt(folder);
            var (raw, version) = ReadFileVersion(folder, name);

            return new InstalledPlugin
            {
                Owner = owner,
                Name = name,
                Folder = folder,
                Receipt = receipt,
                MatchesReceipt = receipt != null && MatchesReceipt(folder, receipt),
                RawFileVersion = raw,
                FileVersion = version,
                IsPending = pending
            };
        }

        private PluginReceipt ReadReceipt(string folder)
        {
            var path = Path.Combine(folder, PluginReceipt.FileName);

            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var receipt = JsonSerializer.Deserialize<PluginReceipt>(File.ReadAllText(path), SerializerOptions);

                if (receipt?.Schema != PluginReceipt.CurrentSchema)
                {
                    _logger.Warn("Plugin receipt {0} has unsupported schema {1}", path, receipt?.Schema);
                    return null;
                }

                if (receipt != null)
                {
                    receipt.Files ??= new Dictionary<string, string>();
                    receipt.Rejected ??= new List<string>();
                }

                return receipt;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Unable to read plugin receipt {0}", path);
                return null;
            }
        }

        private void WriteReceiptOnly(string folder, PluginReceipt receipt)
        {
            File.WriteAllText(Path.Combine(folder, PluginReceipt.FileName), JsonSerializer.Serialize(receipt, SerializerOptions));
        }

        private bool MatchesReceipt(string folder, PluginReceipt receipt)
        {
            if (receipt.Files.Count == 0)
            {
                return false;
            }

            try
            {
                var actual = ComputeHashes(folder, File.GetLastWriteTimeUtc(Path.Combine(folder, PluginReceipt.FileName)).Ticks);

                return actual.Count == receipt.Files.Count &&
                       actual.All(f => receipt.Files.TryGetValue(f.Key, out var hash) && string.Equals(hash, f.Value, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Unable to verify plugin files in {0}", folder);
                return false;
            }
        }

        private Dictionary<string, string> ComputeHashes(string folder, long? generation)
        {
            return Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                .Where(IsRuntimeFile)
                .ToDictionary(f => Path.GetRelativePath(folder, f).Replace('\\', '/'), f => GetHash(f, generation), StringComparer.Ordinal);
        }

        private static bool IsRuntimeFile(string path)
        {
            var name = Path.GetFileName(path);

            return RuntimeExtensions.Contains(Path.GetExtension(name)) ||
                   name.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith(".runtimeconfig.json", StringComparison.OrdinalIgnoreCase);
        }

        private string GetHash(string path, long? generation)
        {
            var info = new FileInfo(path);
            var key = $"{generation}|{path}";

            if (generation != null && _hashes.TryGetValue(key, out var cached) && cached.Length == info.Length && cached.Modified == info.LastWriteTimeUtc)
            {
                return cached.Hash;
            }

            using var stream = File.OpenRead(path);
            var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();

            if (generation != null)
            {
                _hashes[key] = new FileFingerprint(info.Length, info.LastWriteTimeUtc, hash);
            }

            return hash;
        }

        private PluginFileVersion ReadFileVersion(string folder, string name)
        {
            try
            {
                var file = Directory.GetFiles(folder)
                    .Where(f => Path.GetFileName(f).StartsWith("Ocularr.Plugin.", StringComparison.Ordinal) && f.EndsWith(".dll", StringComparison.Ordinal))
                    .OrderBy(f => !Path.GetFileName(f).Equals($"Ocularr.Plugin.{name}.dll", StringComparison.OrdinalIgnoreCase))
                    .ThenBy(f => f, StringComparer.Ordinal)
                    .FirstOrDefault();

                return file == null ? default : ReadVersion(file);
            }
            catch (Exception ex) when (ex is BadImageFormatException or IOException or InvalidOperationException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Unable to read plugin version in {0}", folder);
                return default;
            }
        }

        private static PluginFileVersion ReadVersion(string path)
        {
            using var stream = File.OpenRead(path);
            using var peReader = new PEReader(stream);
            var metadata = peReader.GetMetadataReader();
            var assembly = metadata.GetAssemblyDefinition();

            foreach (var handle in assembly.GetCustomAttributes())
            {
                var attribute = metadata.GetCustomAttribute(handle);

                if (attribute.Constructor.Kind != HandleKind.MemberReference)
                {
                    continue;
                }

                var constructor = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor);

                if (constructor.Parent.Kind != HandleKind.TypeReference ||
                    metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)constructor.Parent).Name) != nameof(AssemblyInformationalVersionAttribute))
                {
                    continue;
                }

                var value = metadata.GetBlobReader(attribute.Value);

                if (value.ReadUInt16() == 1 && value.ReadSerializedString() is { } informational && NuGetVersion.TryParse(informational, out var version))
                {
                    return new PluginFileVersion(informational, version);
                }
            }

            return new PluginFileVersion(assembly.Version.ToString(), new NuGetVersion(assembly.Version));
        }

        private sealed record FileFingerprint(long Length, DateTime Modified, string Hash);

        private readonly record struct PluginFileVersion(string Raw, NuGetVersion Version);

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
                .Where(d => Path.GetFileName(d).Equals(owner, StringComparison.OrdinalIgnoreCase))
                .OrderBy(d => d, StringComparer.Ordinal)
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
