using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using NzbDrone.Common.Composition;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Plugins.Sources
{
    public static class PluginPackage
    {
        public const long MaxPackageBytes = 256L * 1024 * 1024;
        public const long MaxExtractedBytes = 512L * 1024 * 1024;
        public const int MaxEntries = 2000;

        public static void ExtractZip(string packageFile, string destination, string folder = null)
        {
            var prefix = folder == null ? null : folder.TrimEnd('/') + "/";
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long written = 0;

            using var archive = ZipFile.OpenRead(packageFile);

            if (archive.Entries.Count > MaxEntries)
            {
                throw new InvalidDataException($"Plugin package has more than {MaxEntries} entries");
            }

            Directory.CreateDirectory(destination);

            foreach (var entry in archive.Entries)
            {
                var key = entry.FullName.Replace('\\', '/');

                if (prefix != null)
                {
                    if (!key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    key = key[prefix.Length..];
                }

                if (key.Length == 0 || key.EndsWith('/'))
                {
                    continue;
                }

                var segments = ArchiveLimits.GetSafeSegments(key);

                if (segments == null || !names.Add(string.Join('/', segments)))
                {
                    throw new InvalidDataException($"Plugin package contains an unsafe or duplicate entry: {entry.FullName}");
                }

                if (((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                {
                    throw new InvalidDataException($"Plugin package contains a link: {entry.FullName}");
                }

                if (entry.Length > MaxExtractedBytes - written)
                {
                    throw new InvalidDataException($"Plugin package unpacks to more than {MaxExtractedBytes} bytes");
                }

                var path = Path.Combine(new[] { destination }.Concat(segments).ToArray());
                Directory.CreateDirectory(Path.GetDirectoryName(path));

                using var input = entry.Open();
                using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
                written = ArchiveLimits.Copy(input, output, written, MaxExtractedBytes);
            }
        }

        public static List<string> GetEntries(string packageFile)
        {
            using var archive = ZipFile.OpenRead(packageFile);

            return archive.Entries.Select(e => e.FullName).ToList();
        }

        public static void ValidatePluginAssemblies(string folder)
        {
            foreach (var assembly in GetPluginAssemblies(folder))
            {
                var path = Path.Combine(folder, assembly);

                if (!IsManagedAssembly(path))
                {
                    throw new InvalidDataException($"{assembly} is not a valid .NET assembly");
                }

                if (FindIncompatibility(path) is { } problem)
                {
                    throw new InvalidDataException(problem);
                }
            }
        }

        public static bool IsManagedAssembly(string path)
        {
            try
            {
                using var stream = File.OpenRead(path);
                using var reader = new PEReader(stream);

                return reader.HasMetadata && reader.GetMetadataReader().IsAssembly;
            }
            catch (BadImageFormatException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static string FindIncompatibility(string path)
        {
            using var stream = File.OpenRead(path);
            using var reader = new PEReader(stream);
            var metadata = reader.GetMetadataReader();

            return metadata.AssemblyReferences
                .Select(handle => PluginLoadContext.FindIncompatibility(metadata.GetAssemblyReference(handle).GetAssemblyName()))
                .FirstOrDefault(problem => problem != null);
        }

        public static bool ContainsPluginAssembly(string folder)
        {
            return GetPluginAssemblies(folder).Any();
        }

        public static IEnumerable<string> GetPluginAssemblies(string folder)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder)
                    .Select(Path.GetFileName)
                    .Where(f => f.StartsWith("Ocularr.Plugin.", StringComparison.Ordinal) && f.EndsWith(".dll", StringComparison.Ordinal))
                : Enumerable.Empty<string>();
        }
    }
}
