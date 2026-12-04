using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    internal static class MediaFixtureStore
    {
        // A complete local set never downloads; an incomplete one fails instead of downloading.
        public const string ReleaseUrl = "https://github.com/Cularr/OcularrMediaFileFixtures/releases/download/v0.0.4/Ocularr-Media-Files.7z";

        private static readonly ConcurrentDictionary<string, ExceptionDispatchInfo> FailedInstalls = new(StringComparer.OrdinalIgnoreCase);

        private static readonly string[] PageFolders = { "ColorDetection/Pages", "ImageFormats/Pages", "QualityFormats/JpegQuality", "Webtoon/Pages" };

        private static readonly Lazy<Task> PagesAvailable = new(() => EnsureAvailable(MediaRoot, PageFolders, DownloadRelease));

        private static string MediaRoot => Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Media");

        public static byte[] ReadPage(string path)
        {
            PagesAvailable.Value.GetAwaiter().GetResult();

            return File.ReadAllBytes(SafePath(MediaRoot, path));
        }

        public static async Task EnsureAvailable(string root, IReadOnlyCollection<string> files, Func<Task<Stream>> download)
        {
            var missing = files.Where(file => !Exists(SafePath(root, file))).ToList();

            if (missing.Count == 0)
            {
                return;
            }

            if (missing.Count < files.Count)
            {
                throw new InvalidDataException("Local media fixtures are incomplete, add these files to Files/Media: " + string.Join(", ", missing));
            }

            var key = Path.GetFullPath(root);

            if (FailedInstalls.TryGetValue(key, out var failure))
            {
                failure.Throw();
            }

            try
            {
                await Install(root, files, download);
            }
            catch (Exception ex)
            {
                FailedInstalls[key] = ExceptionDispatchInfo.Capture(ex);
                throw;
            }
        }

        public static async Task<Stream> DownloadRelease()
        {
            var url = Environment.GetEnvironmentVariable("OCULARR_MEDIA_FIXTURES_URL") ?? ReleaseUrl;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("OCULARR_MEDIA_FIXTURES_URL must be an HTTPS release archive URL.");
            }

            if (uri.Host.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Media fixtures are missing. Copy the media category folders into Files/Media, or set OCULARR_MEDIA_FIXTURES_URL to the published release archive. The default release URL is a placeholder.");
            }

            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            var temp = new FileStream(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".archive"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose);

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
                using var archive = ArchiveFactory.OpenArchive(stream);
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (archive.IsSolid || archive.Type == ArchiveType.SevenZip)
                {
                    using var reader = archive.ExtractAllEntries();

                    while (reader.MoveToNextEntry())
                    {
                        await Extract(staging, files, seen, reader.Entry, _ => Task.FromResult<Stream>(reader.OpenEntryStream()));
                    }
                }
                else
                {
                    foreach (var entry in archive.Entries)
                    {
                        await Extract(staging, files, seen, entry, token => entry.OpenEntryStreamAsync(token).AsTask());
                    }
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

        private static async Task Extract(string staging, IReadOnlyCollection<string> files, HashSet<string> seen, IEntry entry, Func<CancellationToken, Task<Stream>> open)
        {
            SafePath(staging, entry.Key);
            var name = ReleasePath(entry.Key, files);

            if (!seen.Add(name ?? entry.Key))
            {
                throw new InvalidDataException("Duplicate release entry: " + entry.Key);
            }

            if (entry.IsDirectory || entry.Key.EndsWith('/') || name == null)
            {
                return;
            }

            var path = SafePath(staging, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var input = await open(CancellationToken.None);
            using var output = new FileStream(path, FileMode.CreateNew);
            await input.CopyToAsync(output);
        }

        private static string ReleasePath(string key, IReadOnlyCollection<string> files)
        {
            var separator = key.IndexOf('/');

            foreach (var name in separator > 0 ? new[] { key, key[(separator + 1)..] } : new[] { key })
            {
                if (files.Any(file => name == file || name.StartsWith(file + "/", StringComparison.Ordinal)))
                {
                    return name;
                }
            }

            return null;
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
