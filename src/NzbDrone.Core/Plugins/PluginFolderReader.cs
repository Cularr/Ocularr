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
using NzbDrone.Common.Disk;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginFolderReader
    {
        void WriteReceipt(string folder, PluginReceipt receipt);
        InstalledPlugin Read(string owner, string name, string folder, bool pending);
        PluginReceipt ReadReceipt(string folder);
        void WriteReceiptOnly(string folder, PluginReceipt receipt);
        bool MatchesReceipt(string folder, PluginReceipt receipt);
    }

    public class PluginFolderReader : IPluginFolderReader
    {
        private static readonly HashSet<string> RuntimeExtensions = new(StringComparer.OrdinalIgnoreCase) { ".dll", ".exe", ".so", ".dylib" };

        private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

        private readonly ConcurrentDictionary<string, FileFingerprint> _hashes = new();
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public PluginFolderReader(IDiskProvider diskProvider, Logger logger)
        {
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public void WriteReceipt(string folder, PluginReceipt receipt)
        {
            receipt.Schema = PluginReceipt.CurrentSchema;
            receipt.Files = ComputeHashes(folder, null);

            var path = Path.Combine(folder, PluginReceipt.FileName);
            var temp = path + ".partial";

            _diskProvider.WriteAllText(temp, JsonSerializer.Serialize(receipt, SerializerOptions));
            _diskProvider.ReplaceFile(temp, path);
        }

        public InstalledPlugin Read(string owner, string name, string folder, bool pending)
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

        public PluginReceipt ReadReceipt(string folder)
        {
            var path = Path.Combine(folder, PluginReceipt.FileName);

            if (!_diskProvider.FileExists(path))
            {
                return null;
            }

            try
            {
                var receipt = JsonSerializer.Deserialize<PluginReceipt>(_diskProvider.ReadAllText(path), SerializerOptions);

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

        public void WriteReceiptOnly(string folder, PluginReceipt receipt)
        {
            _diskProvider.WriteAllText(Path.Combine(folder, PluginReceipt.FileName), JsonSerializer.Serialize(receipt, SerializerOptions));
        }

        public bool MatchesReceipt(string folder, PluginReceipt receipt)
        {
            if (receipt.Files.Count == 0)
            {
                return false;
            }

            try
            {
                var actual = ComputeHashes(folder, _diskProvider.FileGetLastWrite(Path.Combine(folder, PluginReceipt.FileName)).Ticks);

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
            return _diskProvider.GetFiles(folder, true)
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
            var length = _diskProvider.GetFileSize(path);
            var modified = _diskProvider.FileGetLastWrite(path);
            var key = $"{generation}|{path}";

            if (generation != null && _hashes.TryGetValue(key, out var cached) && cached.Length == length && cached.Modified == modified)
            {
                return cached.Hash;
            }

            using var stream = _diskProvider.OpenReadStream(path);
            var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();

            if (generation != null)
            {
                _hashes[key] = new FileFingerprint(length, modified, hash);
            }

            return hash;
        }

        private PluginFileVersion ReadFileVersion(string folder, string name)
        {
            try
            {
                var file = _diskProvider.GetFiles(folder, false)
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

        private PluginFileVersion ReadVersion(string path)
        {
            using var stream = _diskProvider.OpenReadStream(path);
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
    }
}
