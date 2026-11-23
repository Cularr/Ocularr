using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MetronInfo;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicArchiveService
    {
        ComicInfoModel ExtractComicInfo(string archivePath);
        MetronInfoModel ExtractMetronInfo(string archivePath);
        ComicMetadata ExtractMetadata(string archivePath);
        List<string> GetImageEntries(string archivePath);
        bool IsIntact(string archivePath);
        IEnumerable<ComicArchiveData> ReadEntries(string archivePath, IReadOnlyCollection<string> entryNames);

        void WriteComicInfo(string archivePath, ComicInfoModel model);
        void WriteMetronInfo(string archivePath, MetronInfoModel model);
        void WriteMetadata(string archivePath, ComicInfoModel comicInfo, MetronInfoModel metronInfo);
        bool CanWrite(string archivePath);
        int CopyToZip(string archivePath, ZipArchive target, long maxBytes);
    }

    public class ComicArchiveService : IComicArchiveService
    {
        private const long MaxXmlEntryBytes = 256 * 1024;
        private const int MaxImageEntryCount = 10_000;

        private readonly IComicInfoXmlParser _comicInfoXmlParser;
        private readonly ICoMetXmlParser _coMetXmlParser;
        private readonly IComicInfoXmlWriter _comicInfoXmlWriter;
        private readonly IMetronInfoXmlParser _metronInfoXmlParser;
        private readonly IMetronInfoXmlWriter _metronInfoXmlWriter;
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly Logger _logger;

        private static readonly HashSet<string> IgnoredEntryPatterns = new(StringComparer.OrdinalIgnoreCase)
        {
            "__macosx", ".ds_store", "thumbs.db", "desktop.ini"
        };

        private static readonly HashSet<string> WritableMetadataEntryNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "ComicInfo.xml", "MetronInfo.xml"
        };

        private static readonly string[] CopiedMetadataEntryNames = { "ComicInfo.xml", "MetronInfo.xml", "Comicbook.xml", "CoMet.xml" };

        public ComicArchiveService(
            IComicInfoXmlParser comicInfoXmlParser,
            ICoMetXmlParser coMetXmlParser,
            IComicInfoXmlWriter comicInfoXmlWriter,
            IMetronInfoXmlParser metronInfoXmlParser,
            IMetronInfoXmlWriter metronInfoXmlWriter,
            IDiskProvider diskProvider,
            IMediaFileAttributeService mediaFileAttributeService,
            Logger logger)
        {
            _comicInfoXmlParser = comicInfoXmlParser;
            _coMetXmlParser = coMetXmlParser;
            _comicInfoXmlWriter = comicInfoXmlWriter;
            _metronInfoXmlParser = metronInfoXmlParser;
            _metronInfoXmlWriter = metronInfoXmlWriter;
            _diskProvider = diskProvider;
            _mediaFileAttributeService = mediaFileAttributeService;
            _logger = logger;
        }

        public ComicInfoModel ExtractComicInfo(string archivePath)
        {
            if (_diskProvider.FolderExists(archivePath))
            {
                using var folderXml = ReadFolderXml(archivePath, "ComicInfo.xml") ?? ReadFolderXml(archivePath, "Comicbook.xml");

                return folderXml == null ? null : _comicInfoXmlParser.Parse(folderXml);
            }

            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return null;
                }

                var entry = FindEntry(archive, "ComicInfo.xml") ?? FindEntry(archive, "Comicbook.xml");

                if (entry == null)
                {
                    _logger.Debug("No ComicInfo.xml found in archive: {0}", archivePath);
                    return null;
                }

                using var ms = ReadEntryLimited(entry, MaxXmlEntryBytes);
                return _comicInfoXmlParser.Parse(ms);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to extract ComicInfo.xml from archive: {0}", archivePath);
                return null;
            }
        }

        public MetronInfoModel ExtractMetronInfo(string archivePath)
        {
            if (_diskProvider.FolderExists(archivePath))
            {
                using var folderXml = ReadFolderXml(archivePath, "MetronInfo.xml");

                return folderXml == null ? null : _metronInfoXmlParser.Parse(folderXml);
            }

            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return null;
                }

                var entry = FindEntry(archive, "MetronInfo.xml");

                if (entry == null)
                {
                    _logger.Debug("No MetronInfo.xml found in archive: {0}", archivePath);
                    return null;
                }

                using var ms = ReadEntryLimited(entry, MaxXmlEntryBytes);
                return _metronInfoXmlParser.Parse(ms);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to extract MetronInfo.xml from archive: {0}", archivePath);
                return null;
            }
        }

        public ComicMetadata ExtractMetadata(string archivePath)
        {
            var metadata = new ComicMetadata();

            if (_diskProvider.FolderExists(archivePath))
            {
                try
                {
                    metadata.MetronInfo = ExtractMetronInfo(archivePath);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Failed to read MetronInfo.xml from folder: {0}", archivePath);
                }

                try
                {
                    metadata.ComicInfo = ExtractComicInfo(archivePath);

                    if (FindFolderFile(archivePath, "ComicInfo.xml") == null && FindFolderFile(archivePath, "Comicbook.xml") == null)
                    {
                        using var coMetXml = ReadFolderXml(archivePath, "CoMet.xml");
                        metadata.ComicInfo = coMetXml == null ? null : _coMetXmlParser.Parse(coMetXml);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Failed to read ComicInfo.xml from folder: {0}", archivePath);
                }

                return metadata;
            }

            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return metadata;
                }

                IArchiveEntry metronInfoEntry = null;
                IArchiveEntry comicInfoEntry = null;
                IArchiveEntry comicbookEntry = null;
                IArchiveEntry coMetEntry = null;

                foreach (var entry in archive.Entries)
                {
                    if (entry.IsDirectory || entry.Key == null)
                    {
                        continue;
                    }

                    var fileName = GetEntryFileName(entry.Key);

                    if (string.Equals(fileName, "MetronInfo.xml", StringComparison.OrdinalIgnoreCase))
                    {
                        metronInfoEntry = Prefer(metronInfoEntry, entry);
                    }
                    else if (string.Equals(fileName, "ComicInfo.xml", StringComparison.OrdinalIgnoreCase))
                    {
                        comicInfoEntry = Prefer(comicInfoEntry, entry);
                    }
                    else if (string.Equals(fileName, "Comicbook.xml", StringComparison.OrdinalIgnoreCase))
                    {
                        comicbookEntry = Prefer(comicbookEntry, entry);
                    }
                    else if (string.Equals(fileName, "CoMet.xml", StringComparison.OrdinalIgnoreCase))
                    {
                        coMetEntry = Prefer(coMetEntry, entry);
                    }

                    if (IsRoot(metronInfoEntry) && IsRoot(comicInfoEntry))
                    {
                        break;
                    }
                }

                if (metronInfoEntry != null)
                {
                    try
                    {
                        using var ms = ReadEntryLimited(metronInfoEntry, MaxXmlEntryBytes);
                        metadata.MetronInfo = _metronInfoXmlParser.Parse(ms);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to parse MetronInfo.xml from archive: {0}", archivePath);
                    }
                }

                comicInfoEntry ??= comicbookEntry;

                if (comicInfoEntry != null)
                {
                    try
                    {
                        using var ms = ReadEntryLimited(comicInfoEntry, MaxXmlEntryBytes);
                        metadata.ComicInfo = _comicInfoXmlParser.Parse(ms);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to parse ComicInfo.xml from archive: {0}", archivePath);
                    }
                }
                else if (coMetEntry != null)
                {
                    try
                    {
                        using var ms = ReadEntryLimited(coMetEntry, MaxXmlEntryBytes);
                        metadata.ComicInfo = _coMetXmlParser.Parse(ms);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to parse CoMet.xml from archive: {0}", archivePath);
                    }
                }

                if (!metadata.HasMetadata)
                {
                    _logger.Debug("No metadata XML files found in archive: {0}", archivePath);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to extract metadata from archive: {0}", archivePath);
            }

            return metadata;
        }

        public List<string> GetImageEntries(string archivePath)
        {
            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return [];
                }

                return GetSortedImageEntries(archive)
                    .Take(MaxImageEntryCount)
                    .Where(e => e.Key != null)
                    .Select(e => e.Key)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to list image entries in archive: {0}", archivePath);
                return [];
            }
        }

        public IEnumerable<ComicArchiveData> ReadEntries(string archivePath, IReadOnlyCollection<string> entryNames)
        {
            var wanted = new HashSet<string>(entryNames, StringComparer.Ordinal);
            using var archive = OpenArchive(archivePath);

            if (archive == null || wanted.Count == 0)
            {
                yield break;
            }

            if (archive.IsSolid || archive.Type == ArchiveType.SevenZip)
            {
                using var reader = archive.ExtractAllEntries();

                while (wanted.Count > 0 && reader.MoveToNextEntry())
                {
                    var data = ReadWantedEntry(archivePath, reader.Entry, reader.OpenEntryStream, wanted);

                    if (data != null)
                    {
                        yield return new ComicArchiveData(reader.Entry.Key, data);
                    }
                }

                yield break;
            }

            foreach (var entry in archive.Entries)
            {
                if (wanted.Count == 0)
                {
                    yield break;
                }

                var data = ReadWantedEntry(archivePath, entry, entry.OpenEntryStream, wanted);

                if (data != null)
                {
                    yield return new ComicArchiveData(entry.Key, data);
                }
            }
        }

        public bool CanWrite(string archivePath)
        {
            if (archivePath.IsNullOrWhiteSpace())
            {
                return false;
            }

            if (_diskProvider.FolderExists(archivePath))
            {
                return true;
            }

            if (!_diskProvider.FileExists(archivePath))
            {
                return false;
            }

            if (!ComicContainerInspector.IsZip(archivePath))
            {
                _logger.Debug("Archive is not a zip container and does not support metadata writing: {0}", archivePath);
                return false;
            }

            return true;
        }

        public void WriteComicInfo(string archivePath, ComicInfoModel model)
        {
            WriteMetadata(archivePath, model ?? throw new ArgumentNullException(nameof(model)), null);
        }

        public void WriteMetronInfo(string archivePath, MetronInfoModel model)
        {
            WriteMetadata(archivePath, null, model ?? throw new ArgumentNullException(nameof(model)));
        }

        public void WriteMetadata(string archivePath, ComicInfoModel comicInfo, MetronInfoModel metronInfo)
        {
            if (!CanWrite(archivePath))
            {
                throw new InvalidOperationException($"Cannot write to archive format: {Path.GetExtension(archivePath)}");
            }

            var entries = new List<ArchiveXml>();

            if (comicInfo != null)
            {
                entries.Add(new ArchiveXml("ComicInfo.xml", _comicInfoXmlWriter.Write(comicInfo)));
            }

            if (metronInfo != null)
            {
                entries.Add(new ArchiveXml("MetronInfo.xml", _metronInfoXmlWriter.Write(metronInfo)));
            }

            if (entries.Any())
            {
                WriteXmlToArchive(archivePath, entries);
            }
        }

        private void WriteXmlToArchive(string archivePath, List<ArchiveXml> entries)
        {
            entries.ForEach(e => ValidateEntryName(e.Name));

            if (_diskProvider.FolderExists(archivePath))
            {
                entries.ForEach(e => WriteFolderXml(archivePath, e.Name, e.Xml));
                return;
            }

            if (!_diskProvider.FileExists(archivePath))
            {
                throw new FileNotFoundException($"Archive not found: {archivePath}");
            }

            var names = string.Join(", ", entries.Select(e => e.Name));

            _logger.Debug("Writing {0} to archive: {1}", names, archivePath);

            var partial = GetPartialPath(archivePath);

            try
            {
                File.Copy(archivePath, partial);

                using (var zipArchive = ZipFile.Open(partial, ZipArchiveMode.Update))
                {
                    foreach (var (entryName, xmlContent) in entries)
                    {
                        var existingEntries = zipArchive.Entries
                            .Where(e => string.Equals(e.Name, entryName, StringComparison.OrdinalIgnoreCase))
                            .ToList();

                        existingEntries.ForEach(e => e.Delete());

                        var newEntry = zipArchive.CreateEntry(entryName, CompressionLevel.Optimal);

                        using var entryStream = newEntry.Open();
                        var xmlBytes = System.Text.Encoding.UTF8.GetBytes(xmlContent);
                        entryStream.Write(xmlBytes, 0, xmlBytes.Length);
                    }
                }

                _mediaFileAttributeService.SetFilePermissions(partial);
                File.Move(partial, archivePath, true);

                _logger.Debug("Successfully wrote {0} to archive: {1}", names, archivePath);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to write {0} to archive: {1}", names, archivePath);

                if (File.Exists(partial))
                {
                    File.Delete(partial);
                }

                throw;
            }
        }

        public bool IsIntact(string archivePath)
        {
            try
            {
                if (ComicContainerInspector.IsZip(archivePath))
                {
                    using var zipFile = new ICSharpCode.SharpZipLib.Zip.ZipFile(archivePath);

                    return zipFile.TestArchive(true);
                }

                if (!ComicContainerInspector.IsArchive(archivePath))
                {
                    return ComicContainerInspector.GetMimeType(archivePath) != null || !ComicContainerInspector.HasArchiveExtension(archivePath);
                }

                using var archive = ArchiveFactory.Open(archivePath);
                using var reader = archive.ExtractAllEntries();

                while (reader.MoveToNextEntry())
                {
                    if (!reader.Entry.IsDirectory)
                    {
                        using var stream = reader.OpenEntryStream();
                        stream.CopyTo(Stream.Null);
                    }
                }

                return true;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not UnauthorizedAccessException and not FileNotFoundException and not DirectoryNotFoundException)
            {
                _logger.Debug(ex, "Archive failed integrity check: {0}", archivePath);
                return false;
            }
        }

        public static string GetPartialPath(string path)
        {
            var suffix = "." + Guid.NewGuid().ToString("N") + ".partial";
            var fileName = Path.GetFileName(path).Truncate(LongPathSupport.MaxFileNameLength - suffix.Length);

            return Path.Combine(Path.GetDirectoryName(path), fileName + suffix);
        }

        public int CopyToZip(string archivePath, ZipArchive target, long maxBytes)
        {
            using var archive = OpenArchive(archivePath) ?? throw new InvalidDataException($"Unable to open archive: {archivePath}");
            var files = new List<IArchiveEntry>();
            var entries = 0;

            foreach (var entry in archive.Entries)
            {
                if (++entries > ArchiveLimits.MaxEntries || entry.IsEncrypted || ArchiveLimits.IsLink(entry))
                {
                    _logger.Debug("Archive has entries that can't be repacked safely: {0}", archivePath);
                    return 0;
                }

                if (!entry.IsDirectory && entry.Key != null)
                {
                    files.Add(entry);
                }
            }

            var images = files.Where(e => IsImageEntry(e.Key)).ToList();
            var metadata = files.Where(e => CopiedMetadataEntryNames.Contains(GetEntryFileName(e.Key), StringComparer.OrdinalIgnoreCase)).ToList();
            var names = images.Select(e => GetPlainEntryName(e.Key)).ToList();
            var unknown = files.Where(e => !IsImageEntry(e.Key) &&
                                           !metadata.Contains(e) &&
                                           !IgnoredEntryPatterns.Any(p => e.Key.ToLowerInvariant().Contains(p)) &&
                                           !GetEntryFileName(e.Key).StartsWith('.'));

            if (unknown.Any() ||
                names.Any(n => n == null) ||
                metadata.GroupBy(e => GetEntryFileName(e.Key), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1) ||
                names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count ||
                images.Any(e => e.Size > ComicImageReader.MaxImageBytes) ||
                metadata.Any(e => e.Size > MaxXmlEntryBytes) ||
                files.Sum(e => Math.Max(e.Size, 0)) > maxBytes)
            {
                _logger.Debug("Archive has content that can't be repacked unchanged: {0}", archivePath);
                return 0;
            }

            var wanted = new Dictionary<string, ArchiveEntryDestination>(StringComparer.Ordinal);

            for (var i = 0; i < images.Count; i++)
            {
                wanted[images[i].Key] = new ArchiveEntryDestination(names[i], true);
            }

            foreach (var entry in metadata)
            {
                wanted[entry.Key] = new ArchiveEntryDestination(CopiedMetadataEntryNames.First(n => n.Equals(GetEntryFileName(entry.Key), StringComparison.OrdinalIgnoreCase)), false);
            }

            long written = 0;
            var pages = 0;

            void Copy(IEntry entry, Func<Stream> open)
            {
                if (entry.IsDirectory || entry.Key == null || !wanted.Remove(entry.Key, out var copy))
                {
                    return;
                }

                using var input = open();
                using var output = target.CreateEntry(copy.Name, copy.IsPage ? CompressionLevel.NoCompression : CompressionLevel.Optimal).Open();
                written = ArchiveLimits.Copy(input, output, written, maxBytes, copy.IsPage ? ComicImageReader.MaxImageBytes : MaxXmlEntryBytes);
                pages += copy.IsPage ? 1 : 0;
            }

            if (archive.IsSolid || archive.Type == ArchiveType.SevenZip)
            {
                using var reader = archive.ExtractAllEntries();

                while (reader.MoveToNextEntry())
                {
                    Copy(reader.Entry, reader.OpenEntryStream);
                }
            }
            else
            {
                foreach (var entry in files)
                {
                    Copy(entry, entry.OpenEntryStream);
                }
            }

            return wanted.Count == 0 ? pages : 0;
        }

        public static bool IsImageEntry(string entryKey)
        {
            if (entryKey.IsNullOrWhiteSpace())
            {
                return false;
            }

            var lowerKey = entryKey.ToLowerInvariant();
            if (IgnoredEntryPatterns.Any(p => lowerKey.Contains(p)))
            {
                return false;
            }

            var fileName = GetEntryFileName(entryKey);

            if (fileName.Length == 0 || fileName.StartsWith('.'))
            {
                return false;
            }

            var extension = Path.GetExtension(fileName);
            return MediaFileExtensions.ImageExtensions.Contains(extension);
        }

        private static string GetPlainEntryName(string entryKey)
        {
            var name = entryKey.Replace('\\', '/');

            return ArchiveLimits.GetSafeSegments(entryKey) is { } segments && string.Join('/', segments) == name ? name : null;
        }

        private MemoryStream ReadFolderXml(string folder, string fileName)
        {
            var path = FindFolderFile(folder, fileName);

            if (path == null)
            {
                return null;
            }

            try
            {
                using var stream = _diskProvider.OpenReadStream(path);

                return LimitedRead.ToMemory(stream, MaxXmlEntryBytes, path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Failed to read {0}", path);
                return null;
            }
        }

        private void WriteFolderXml(string folder, string fileName, string xmlContent)
        {
            var target = Path.Combine(folder, fileName);
            var partial = GetPartialPath(target);

            _logger.Debug("Writing {0} to comic folder: {1}", fileName, folder);

            try
            {
                _diskProvider.WriteAllText(partial, xmlContent);

                foreach (var duplicate in _diskProvider.GetFiles(folder, false).Where(f => Path.GetFileName(f).Equals(fileName, StringComparison.OrdinalIgnoreCase) && !Path.GetFileName(f).Equals(fileName, StringComparison.Ordinal)))
                {
                    _diskProvider.DeleteFile(duplicate);
                }

                _diskProvider.MoveFile(partial, target, true);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to write {0} to comic folder: {1}", fileName, folder);

                if (_diskProvider.FileExists(partial))
                {
                    _diskProvider.DeleteFile(partial);
                }

                throw;
            }
        }

        private string FindFolderFile(string folder, string fileName)
        {
            return _diskProvider.GetFiles(folder, false)
                                .Where(f => Path.GetFileName(f).Equals(fileName, StringComparison.OrdinalIgnoreCase))
                                .OrderBy(f => Path.GetFileName(f).Equals(fileName, StringComparison.Ordinal) ? 0 : 1)
                                .FirstOrDefault();
        }

        private static MemoryStream ReadEntryLimited(IArchiveEntry entry, long maxBytes)
        {
            using var entryStream = entry.OpenEntryStream();

            return LimitedRead.ToMemory(entryStream, maxBytes, entry.Key);
        }

        private MemoryStream ReadWantedEntry(string archivePath, IEntry entry, Func<Stream> open, HashSet<string> wanted)
        {
            if (entry.IsDirectory || entry.Key == null || !wanted.Remove(entry.Key))
            {
                return null;
            }

            try
            {
                using var stream = open();

                return LimitedRead.ToMemory(stream, ComicImageReader.MaxImageBytes, entry.Key);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                _logger.Debug(ex, "Failed to read entry {0} from archive: {1}", entry.Key, archivePath);
                return null;
            }
        }

        private static IArchiveEntry FindEntry(IArchive archive, string fileName)
        {
            return archive.Entries.Where(e =>
                !e.IsDirectory &&
                e.Key != null &&
                string.Equals(GetEntryFileName(e.Key), fileName, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => !IsRoot(e))
                .FirstOrDefault();
        }

        private static IArchiveEntry Prefer(IArchiveEntry current, IArchiveEntry entry)
        {
            return current == null || (!IsRoot(current) && IsRoot(entry)) ? entry : current;
        }

        private static bool IsRoot(IArchiveEntry entry)
        {
            return entry != null && entry.Key.IndexOfAny(['/', '\\']) < 0;
        }

        private static string GetEntryFileName(string entryKey)
        {
            if (entryKey.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var idx = entryKey.LastIndexOfAny(['/', '\\']);
            return idx >= 0 ? entryKey[(idx + 1)..] : entryKey;
        }

        private static void ValidateEntryName(string entryName)
        {
            if (entryName.IsNullOrWhiteSpace())
            {
                throw new ArgumentException("Entry name cannot be empty.", nameof(entryName));
            }

            if (entryName.Contains("..") ||
                entryName.Contains('/') ||
                entryName.Contains('\\') ||
                Path.IsPathRooted(entryName))
            {
                throw new ArgumentException($"Entry name contains invalid path characters: '{entryName}'", nameof(entryName));
            }

            if (!WritableMetadataEntryNames.Contains(entryName))
            {
                throw new ArgumentException($"Entry name '{entryName}' is not an allowed metadata file name.", nameof(entryName));
            }
        }

        private static IArchive OpenArchive(string archivePath)
        {
            try
            {
                return ArchiveFactory.Open(archivePath);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                NLog.LogManager.GetCurrentClassLogger().Warn(ex, "Failed to open archive: {0}", archivePath);
                return null;
            }
        }

        private IEnumerable<IArchiveEntry> GetSortedImageEntries(IArchive archive)
        {
            return archive.Entries
                .Where(e => !e.IsDirectory && e.Key != null && IsImageEntry(e.Key))
                .OrderBy(e => e.Key, ComicPageComparer.Instance);
        }

        private sealed record ArchiveXml(string Name, string Xml);

        private sealed record ArchiveEntryDestination(string Name, bool IsPage);
    }
}
