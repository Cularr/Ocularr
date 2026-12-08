using System;
using System.IO;
using System.Linq;
using System.Text;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles.MetronInfo;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicArchiveMetadataReader
    {
        ComicInfoModel ExtractComicInfo(string archivePath);
        MetronInfoModel ExtractMetronInfo(string archivePath);
        ComicMetadata ExtractMetadata(string archivePath);
        ComicInfoModel ExtractSidecarComicInfo(string path);
    }

    public class ComicArchiveMetadataReader : IComicArchiveMetadataReader
    {
        private readonly IComicArchiveService _comicArchiveService;
        private readonly IComicInfoXmlParser _comicInfoXmlParser;
        private readonly ICoMetXmlParser _coMetXmlParser;
        private readonly IMetronInfoXmlParser _metronInfoXmlParser;
        private readonly IComicBookInfoParser _comicBookInfoParser;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public ComicArchiveMetadataReader(
            IComicArchiveService comicArchiveService,
            IComicInfoXmlParser comicInfoXmlParser,
            ICoMetXmlParser coMetXmlParser,
            IMetronInfoXmlParser metronInfoXmlParser,
            IComicBookInfoParser comicBookInfoParser,
            IDiskProvider diskProvider,
            Logger logger)
        {
            _comicArchiveService = comicArchiveService;
            _comicInfoXmlParser = comicInfoXmlParser;
            _coMetXmlParser = coMetXmlParser;
            _metronInfoXmlParser = metronInfoXmlParser;
            _comicBookInfoParser = comicBookInfoParser;
            _diskProvider = diskProvider;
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
                using var archive = _comicArchiveService.OpenArchive(archivePath);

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

                using var ms = ReadEntryLimited(entry, ComicArchiveEntries.MaxXmlEntryBytes);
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
                using var archive = _comicArchiveService.OpenArchive(archivePath);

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

                using var ms = ReadEntryLimited(entry, ComicArchiveEntries.MaxXmlEntryBytes);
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
                using var archive = _comicArchiveService.OpenArchive(archivePath);

                if (archive == null)
                {
                    return WithSidecarComicInfo(archivePath, metadata);
                }

                if (archive.Entries.Any(e => !e.IsDirectory && e.IsEncrypted))
                {
                    _logger.Debug("Archive is password protected: {0}", archivePath);
                    metadata.IsEncrypted = true;
                    return metadata;
                }

                IArchiveEntry metronInfoEntry = null;
                IArchiveEntry comicInfoEntry = null;
                IArchiveEntry comicbookEntry = null;
                IArchiveEntry coMetEntry = null;
                IArchiveEntry comicBookInfoEntry = null;

                foreach (var entry in archive.Entries)
                {
                    if (entry.IsDirectory || entry.Key == null)
                    {
                        continue;
                    }

                    var fileName = ComicArchiveEntries.GetEntryFileName(entry.Key);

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
                    else if (string.Equals(fileName, ComicBookInfoParser.FileName, StringComparison.OrdinalIgnoreCase))
                    {
                        comicBookInfoEntry = Prefer(comicBookInfoEntry, entry);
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
                        using var ms = ReadEntryLimited(metronInfoEntry, ComicArchiveEntries.MaxXmlEntryBytes);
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
                        using var ms = ReadEntryLimited(comicInfoEntry, ComicArchiveEntries.MaxXmlEntryBytes);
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
                        using var ms = ReadEntryLimited(coMetEntry, ComicArchiveEntries.MaxXmlEntryBytes);
                        metadata.ComicInfo = _coMetXmlParser.Parse(ms);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to parse CoMet.xml from archive: {0}", archivePath);
                    }
                }
                else
                {
                    metadata.ComicInfo = ReadComicBookInfo(archivePath, archive, comicBookInfoEntry);
                }

                if (!metadata.HasMetadata)
                {
                    _logger.Debug("No metadata XML files found in archive: {0}", archivePath);
                }
            }
            catch (CryptographicException)
            {
                _logger.Debug("Archive is password protected: {0}", archivePath);
                metadata.IsEncrypted = true;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to extract metadata from archive: {0}", archivePath);
            }

            return metadata.IsEncrypted ? metadata : WithSidecarComicInfo(archivePath, metadata);
        }

        public ComicInfoModel ExtractSidecarComicInfo(string path)
        {
            try
            {
                using var sidecar = ReadFolderXml(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ".xml");
                return sidecar == null ? null : _comicInfoXmlParser.Parse(sidecar);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to parse ComicInfo sidecar of: {0}", path);
                return null;
            }
        }

        private ComicMetadata WithSidecarComicInfo(string path, ComicMetadata metadata)
        {
            metadata.ComicInfo ??= ExtractSidecarComicInfo(path);

            return metadata;
        }

        private ComicInfoModel ReadComicBookInfo(string archivePath, IArchive archive, IArchiveEntry entry)
        {
            try
            {
                if (entry != null)
                {
                    using var reader = new StreamReader(ReadEntryLimited(entry, ComicArchiveEntries.MaxXmlEntryBytes));
                    var comicInfo = _comicBookInfoParser.Parse(reader.ReadToEnd());

                    if (comicInfo != null)
                    {
                        return comicInfo;
                    }
                }

                if (archive.Type != ArchiveType.Zip)
                {
                    return null;
                }

                using var stream = _diskProvider.OpenReadStream(archivePath);
                using var zip = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read, false, Encoding.UTF8);

                return _comicBookInfoParser.Parse(zip.Comment);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read ComicBookInfo from archive: {0}", archivePath);
                return null;
            }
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

                return LimitedRead.ToMemory(stream, ComicArchiveEntries.MaxXmlEntryBytes, path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Failed to read {0}", path);
                return null;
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

        private static IArchiveEntry FindEntry(IArchive archive, string fileName)
        {
            return archive.Entries.Where(e =>
                !e.IsDirectory &&
                e.Key != null &&
                string.Equals(ComicArchiveEntries.GetEntryFileName(e.Key), fileName, StringComparison.OrdinalIgnoreCase))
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
    }
}
