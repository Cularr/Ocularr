using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace NzbDrone.Core.MediaFiles
{
    public interface IArchivePackExtractor
    {
        bool IsPack(string path);
        ArchivePackExtraction Extract(string path);
        ArchivePackExtraction ExtractForReview(string path);
        void CleanupReviews(IEnumerable<string> importedPaths);
        void Cleanup(ArchivePackExtraction extraction);
    }

    public class ArchivePackExtraction
    {
        public string PackPath { get; set; }
        public string StagingFolder { get; set; }
        public List<string> Files { get; set; } = new();
        public string Error { get; set; }
        public bool Encrypted { get; set; }
        public bool Success => Error == null;
    }

    public class ArchivePackLimits
    {
        public long MaxTotalBytes { get; set; } = 50L * 1024 * 1024 * 1024;
        public int MaxEntries { get; set; } = 10_000;
        public long MinFreeSpaceBytes { get; set; } = 100L * 1024 * 1024;
        public long MaxExpansion { get; set; } = 10;
    }

    public class ArchivePackExtractor : IArchivePackExtractor
    {
        public const string StagingRoot = "ocularr_unpack";
        public const string ReviewPrefix = "manual-";
        private const int MaxPackImages = 2;

        private readonly IDiskProvider _diskProvider;
        private readonly IComicContainerInspector _comicContainerInspector;
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public ArchivePackExtractor(IDiskProvider diskProvider, IComicContainerInspector comicContainerInspector, IAppFolderInfo appFolderInfo, IConfigService configService, Logger logger)
        {
            _diskProvider = diskProvider;
            _comicContainerInspector = comicContainerInspector;
            _appFolderInfo = appFolderInfo;
            _configService = configService;
            _logger = logger;
        }

        public ArchivePackLimits Limits { get; set; } = new();

        public bool IsPack(string path)
        {
            try
            {
                if (!_diskProvider.FileExists(path) || !_comicContainerInspector.IsArchive(path))
                {
                    return false;
                }

                using var archive = ArchiveFactory.OpenArchive(path);
                var entries = 0;
                var pages = 0;
                var media = 0;

                foreach (var entry in archive.Entries)
                {
                    if (++entries > Limits.MaxEntries)
                    {
                        return false;
                    }

                    if (entry.IsDirectory || entry.Key == null)
                    {
                        continue;
                    }

                    var name = EntryName(entry.Key);

                    if (ComicFolder.IsPage(name))
                    {
                        pages++;
                    }

                    if (IsMediaEntry(name))
                    {
                        media++;
                    }
                }

                return media > 0 && (pages == 0 || (media > 1 && pages <= Math.Max(MaxPackImages, media)));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                _logger.Debug(ex, "Unable to inspect archive {0}", path);
                return false;
            }
        }

        public ArchivePackExtraction Extract(string path)
        {
            return Extract(path, Path.Combine(_appFolderInfo.TempFolder, StagingRoot, Guid.NewGuid().ToString("N")));
        }

        public ArchivePackExtraction ExtractForReview(string path)
        {
            var key = $"{Path.GetFullPath(path)}|{_diskProvider.GetFileSize(path)}|{_diskProvider.FileGetLastWrite(path).Ticks}";
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16].ToLowerInvariant();
            var stagingFolder = Path.Combine(_appFolderInfo.TempFolder, StagingRoot, ReviewPrefix + hash);

            if (_diskProvider.FolderExists(stagingFolder))
            {
                return new ArchivePackExtraction
                {
                    PackPath = path,
                    StagingFolder = stagingFolder,
                    Files = _diskProvider.GetFiles(stagingFolder, true).ToList()
                };
            }

            return Extract(path, stagingFolder);
        }

        public void CleanupReviews(IEnumerable<string> importedPaths)
        {
            var root = Path.Combine(_appFolderInfo.TempFolder, StagingRoot);

            var folders = importedPaths.Where(p => root.IsParentPath(p))
                                       .Select(p => Path.Combine(root, root.GetRelativePath(p).Split('/', '\\')[0]))
                                       .Where(f => Path.GetFileName(f).StartsWith(ReviewPrefix, StringComparison.Ordinal))
                                       .Distinct()
                                       .ToList();

            foreach (var folder in folders.Where(_diskProvider.FolderExists))
            {
                if (_diskProvider.GetFiles(folder, true).Any(f => IsMediaEntry(Path.GetFileName(f)) || ComicFolder.IsPage(Path.GetFileName(f))))
                {
                    continue;
                }

                Cleanup(new ArchivePackExtraction { StagingFolder = folder });
            }
        }

        private ArchivePackExtraction Extract(string path, string stagingFolder)
        {
            var extraction = new ArchivePackExtraction
            {
                PackPath = path,
                StagingFolder = stagingFolder
            };

            try
            {
                _diskProvider.CreateFolder(extraction.StagingFolder);
                ExtractEntries(path, extraction);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                extraction.Encrypted |= ex is SharpCompress.Common.CryptographicException;
                extraction.Error = ex is InvalidDataException ? ex.Message : $"Unable to unpack archive: {ex.Message}";
            }

            if (!extraction.Success)
            {
                _logger.Warn("Unable to unpack {0}: {1}", path, extraction.Error);
                Cleanup(extraction);
                extraction.Files.Clear();
            }

            return extraction;
        }

        public void Cleanup(ArchivePackExtraction extraction)
        {
            try
            {
                if (_diskProvider.FolderExists(extraction.StagingFolder))
                {
                    _diskProvider.DeleteFolder(extraction.StagingFolder, true);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Unable to remove unpack folder {0}", extraction.StagingFolder);
            }
        }

        private void ExtractEntries(string path, ArchivePackExtraction extraction)
        {
            var freeSpace = _diskProvider.GetAvailableSpace(extraction.StagingFolder);
            var reserve = Math.Max(Limits.MinFreeSpaceBytes, _configService.MinimumFreeSpaceWhenImporting * 1024L * 1024L);
            var maxBytes = Math.Min(Limits.MaxTotalBytes, _diskProvider.GetFileSize(path) * Limits.MaxExpansion);
            var state = new ExtractionState
            {
                Root = Path.GetFullPath(extraction.StagingFolder) + Path.DirectorySeparatorChar,
                MaxBytes = freeSpace.HasValue ? Math.Min(maxBytes, freeSpace.Value - reserve) : maxBytes
            };

            if (state.MaxBytes <= 0)
            {
                throw new InvalidDataException("Not enough free space to unpack archive");
            }

            using var archive = ArchiveFactory.OpenArchive(path);

            foreach (var (entry, open) in ArchiveLimits.InOrder(archive))
            {
                ExtractEntry(path, entry, open, extraction, state);
            }

            if (extraction.Files.Count == 0)
            {
                throw new InvalidDataException("Archive contains no comic files");
            }
        }

        private void ExtractEntry(string path, IEntry entry, Func<Stream> open, ArchivePackExtraction extraction, ExtractionState state)
        {
            if (++state.Entries > Limits.MaxEntries)
            {
                throw new InvalidDataException($"Archive has more than {Limits.MaxEntries} entries");
            }

            if (entry.IsEncrypted)
            {
                extraction.Encrypted = true;
                throw new InvalidDataException("Archive is encrypted");
            }

            var target = GetTargetPath(state.Root, entry.Key);

            if (ArchiveLimits.IsLink(entry))
            {
                throw new InvalidDataException($"Archive entry '{entry.Key}' is a link");
            }

            if (entry.IsDirectory)
            {
                return;
            }

            var size = Math.Max(entry.Size, 0);

            if (size > state.MaxBytes - state.Declared)
            {
                throw new InvalidDataException($"Archive unpacks to more than {state.MaxBytes} bytes");
            }

            state.Declared += size;

            if (!IsMediaEntry(target))
            {
                _logger.Debug("Skipping non comic entry {0} in {1}", entry.Key, path);
                return;
            }

            _diskProvider.EnsureFolder(Path.GetDirectoryName(target));

            using (var input = open())
            using (var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                state.Written = ArchiveLimits.Copy(input, output, state.Written, state.MaxBytes);
            }

            extraction.Files.Add(target);
        }

        private static string GetTargetPath(string root, string key)
        {
            if (key.IsNullOrWhiteSpace())
            {
                throw new InvalidDataException("Archive entry has no name");
            }

            var segments = ArchiveLimits.GetSafeSegments(key) ?? throw new InvalidDataException($"Archive entry '{key}' has an unsafe path");

            var target = Path.GetFullPath(Path.Combine(root, Path.Combine(segments)));

            if (!target.StartsWith(root, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Archive entry '{key}' has an unsafe path");
            }

            return target;
        }

        private static string EntryName(string key)
        {
            return key.Replace('\\', '/').Split('/').Last();
        }

        private static bool IsMediaEntry(string name)
        {
            var extension = Path.GetExtension(name);

            return MediaFileExtensions.Extensions.Contains(extension) &&
                   !FileExtensions.DangerousExtensions.Contains(extension) &&
                   !FileExtensions.ExecutableExtensions.Contains(extension);
        }

        private class ExtractionState
        {
            public string Root { get; set; }
            public long MaxBytes { get; set; }
            public int Entries { get; set; }
            public long Written { get; set; }
            public long Declared { get; set; }
        }
    }
}
