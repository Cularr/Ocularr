using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace NzbDrone.Core.Test.MediaFiles
{
    internal static class MediaFixtureStore
    {
        // Replace when a public fixture release exists. A complete local set never downloads.
        public const string ReleaseUrl = "https://example.invalid/ocularr-media-files/releases/v1/media.zip";

        public static async Task EnsureAvailable(string root, IReadOnlyCollection<string> files, Func<Task<Stream>> download)
        {
            foreach (var file in files)
            {
                if (!Exists(SafePath(root, file)))
                {
                    await Install(root, files, download);
                    return;
                }
            }
        }

        public static async Task<Stream> DownloadRelease()
        {
            var url = Environment.GetEnvironmentVariable("OCULARR_MEDIA_FIXTURES_URL") ?? ReleaseUrl;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("OCULARR_MEDIA_FIXTURES_URL must be an HTTPS release ZIP URL.");
            }

            if (uri.Host.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Media fixtures are missing. Copy the media category folders into Files/Media, or set OCULARR_MEDIA_FIXTURES_URL to the published release ZIP. The default release URL is a placeholder.");
            }

            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            var temp = new FileStream(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".zip"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose);
            try
            {
                await response.Content.CopyToAsync(temp);
                temp.Position = 0;
                return temp;
            }
            catch
            {
                await temp.DisposeAsync();
                throw;
            }
        }

        private static async Task Install(string root, IReadOnlyCollection<string> files, Func<Task<Stream>> download)
        {
            var staging = Path.Combine(Path.GetTempPath(), "ocularr-media-" + Guid.NewGuid());
            Directory.CreateDirectory(staging);

            try
            {
                using var stream = await download();
                using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in zip.Entries)
                {
                    var path = SafePath(staging, entry.FullName);
                    if (!seen.Add(entry.FullName))
                    {
                        throw new InvalidDataException("Duplicate release entry: " + entry.FullName);
                    }

                    if (entry.FullName.EndsWith('/') || !files.Any(file => entry.FullName == file || entry.FullName.StartsWith(file + "/", StringComparison.Ordinal)))
                    {
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    await entry.ExtractToFileAsync(path);
                }

                foreach (var file in files)
                {
                    if (!Exists(SafePath(root, file)) && !Exists(SafePath(staging, file)))
                    {
                        throw new InvalidDataException("Release does not contain the missing media fixture: " + file);
                    }
                }

                foreach (var file in files)
                {
                    var destination = SafePath(root, file);

                    if (Exists(destination))
                    {
                        continue;
                    }

                    var source = SafePath(staging, file);

                    if (Directory.Exists(source))
                    {
                        foreach (var entry in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                        {
                            var target = Path.Combine(destination, Path.GetRelativePath(source, entry));
                            Directory.CreateDirectory(Path.GetDirectoryName(target));
                            File.Copy(entry, target);
                        }
                    }
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(destination));
                        File.Copy(source, destination);
                    }
                }
            }
            finally
            {
                Directory.Delete(staging, true);
            }
        }

        private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

        private static string SafePath(string root, string relative)
        {
            if (Path.IsPathRooted(relative) || relative.Contains(':') || relative.Contains('\\') || Array.Exists(relative.Split('/'), part => part == ".."))
            {
                throw new InvalidDataException("Unsafe release entry: " + relative);
            }

            var prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var path = Path.GetFullPath(Path.Combine(root, relative));

            if (!path.StartsWith(prefix, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Release entry escapes destination: " + relative);
            }

            return path;
        }
    }
}
