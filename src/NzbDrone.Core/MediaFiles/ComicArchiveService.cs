using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicArchiveService
    {
        List<string> GetImageEntries(string archivePath);
        bool IsIntact(string archivePath);
        IEnumerable<ComicArchiveData> ReadEntries(string archivePath, IReadOnlyCollection<string> entryNames);
        IArchive OpenArchive(string archivePath);
    }

    public class ComicArchiveService : IComicArchiveService
    {
        private const int MaxImageEntryCount = 10_000;

        private readonly IDiskProvider _diskProvider;
        private readonly IComicContainerInspector _comicContainerInspector;
        private readonly Logger _logger;

        public ComicArchiveService(IDiskProvider diskProvider, IComicContainerInspector comicContainerInspector, Logger logger)
        {
            _diskProvider = diskProvider;
            _comicContainerInspector = comicContainerInspector;
            _logger = logger;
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

            foreach (var (entry, open) in ArchiveLimits.InOrder(archive))
            {
                if (wanted.Count == 0)
                {
                    yield break;
                }

                var data = ReadWantedEntry(archivePath, entry, open, wanted);

                if (data != null)
                {
                    yield return new ComicArchiveData(entry.Key, data);
                }
            }
        }

        public bool IsIntact(string archivePath)
        {
            try
            {
                if (_comicContainerInspector.IsZip(archivePath))
                {
                    using var zipFile = new ICSharpCode.SharpZipLib.Zip.ZipFile(_diskProvider.OpenReadStream(archivePath));

                    return zipFile.TestArchive(true);
                }

                if (!_comicContainerInspector.IsArchive(archivePath))
                {
                    return _comicContainerInspector.GetMimeType(archivePath) != null || !_comicContainerInspector.HasArchiveExtension(archivePath);
                }

                using var archive = ArchiveFactory.OpenArchive(archivePath);

                foreach (var (entry, open) in ArchiveLimits.InOrder(archive).Where(e => !e.Entry.IsDirectory))
                {
                    using var stream = open();
                    stream.CopyTo(Stream.Null);
                }

                return true;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not UnauthorizedAccessException and not FileNotFoundException and not DirectoryNotFoundException)
            {
                _logger.Debug(ex, "Archive failed integrity check: {0}", archivePath);
                return false;
            }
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

                return LimitedRead.ToImage(stream, entry.Size, ComicImageReader.MaxSampleBytes, entry.Key);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                _logger.Debug(ex, "Failed to read entry {0} from archive: {1}", entry.Key, archivePath);
                return null;
            }
        }

        public IArchive OpenArchive(string archivePath)
        {
            try
            {
                return ArchiveFactory.OpenArchive(archivePath);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not CryptographicException)
            {
                _logger.Warn(ex, "Failed to open archive: {0}", archivePath);
                return null;
            }
        }

        private IEnumerable<IArchiveEntry> GetSortedImageEntries(IArchive archive)
        {
            return archive.Entries
                .Where(e => !e.IsDirectory && e.Key != null && ComicArchiveEntries.IsImageEntry(e.Key))
                .OrderBy(e => e.Key, ComicPageComparer.Instance);
        }
    }
}
