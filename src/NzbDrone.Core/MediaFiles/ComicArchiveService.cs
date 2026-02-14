using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using SharpCompress.Archives;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicArchiveService
    {
        ComicInfoModel ExtractComicInfo(string archivePath);
        Stream GetFirstImageEntry(string archivePath);
        List<string> GetImageEntries(string archivePath);
        Stream GetEntryStream(string archivePath, string entryName);
        int GetImageCount(string archivePath);
    }

    public class ComicArchiveService : IComicArchiveService
    {
        private readonly IComicInfoXmlParser _comicInfoXmlParser;
        private readonly Logger _logger;

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp", ".avif", ".bmp", ".tiff", ".tif"
        };

        private static readonly HashSet<string> IgnoredEntryPatterns = new(StringComparer.OrdinalIgnoreCase)
        {
            "__macosx", ".ds_store", "thumbs.db", "desktop.ini"
        };

        public ComicArchiveService(IComicInfoXmlParser comicInfoXmlParser, Logger logger)
        {
            _comicInfoXmlParser = comicInfoXmlParser;
            _logger = logger;
        }

        public ComicInfoModel ExtractComicInfo(string archivePath)
        {
            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return null;
                }

                var comicInfoEntry = archive.Entries
                    .FirstOrDefault(e => !e.IsDirectory &&
                                         e.Key != null &&
                                         e.Key.EndsWith("ComicInfo.xml", StringComparison.OrdinalIgnoreCase));

                if (comicInfoEntry == null)
                {
                    _logger.Debug("No ComicInfo.xml found in archive: {0}", archivePath);
                    return null;
                }

                using var entryStream = comicInfoEntry.OpenEntryStream();
                using var memoryStream = new MemoryStream();
                entryStream.CopyTo(memoryStream);
                memoryStream.Position = 0;

                return _comicInfoXmlParser.Parse(memoryStream);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to extract ComicInfo.xml from archive: {0}", archivePath);
                return null;
            }
        }

        public Stream GetFirstImageEntry(string archivePath)
        {
            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return null;
                }

                var imageEntry = GetSortedImageEntries(archive).FirstOrDefault();

                if (imageEntry == null)
                {
                    _logger.Debug("No image entries found in archive: {0}", archivePath);
                    return null;
                }

                using var entryStream = imageEntry.OpenEntryStream();
                var memoryStream = new MemoryStream();
                entryStream.CopyTo(memoryStream);
                memoryStream.Position = 0;

                return memoryStream;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to get first image from archive: {0}", archivePath);
                return null;
            }
        }

        public List<string> GetImageEntries(string archivePath)
        {
            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return new List<string>();
                }

                return GetSortedImageEntries(archive)
                    .Where(e => e.Key != null)
                    .Select(e => e.Key)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to list image entries in archive: {0}", archivePath);
                return new List<string>();
            }
        }

        public Stream GetEntryStream(string archivePath, string entryName)
        {
            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return null;
                }

                var entry = archive.Entries.FirstOrDefault(e =>
                    !e.IsDirectory && e.Key != null && e.Key.Equals(entryName, StringComparison.OrdinalIgnoreCase));

                if (entry == null)
                {
                    return null;
                }

                using var entryStream = entry.OpenEntryStream();
                var memoryStream = new MemoryStream();
                entryStream.CopyTo(memoryStream);
                memoryStream.Position = 0;

                return memoryStream;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to get entry {0} from archive: {1}", entryName, archivePath);
                return null;
            }
        }

        public int GetImageCount(string archivePath)
        {
            try
            {
                using var archive = OpenArchive(archivePath);

                if (archive == null)
                {
                    return 0;
                }

                return GetSortedImageEntries(archive).Count();
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to count images in archive: {0}", archivePath);
                return 0;
            }
        }

        private static IArchive OpenArchive(string archivePath)
        {
            try
            {
                return ArchiveFactory.OpenArchive(archivePath);
            }
            catch
            {
                return null;
            }
        }

        private IEnumerable<IArchiveEntry> GetSortedImageEntries(IArchive archive)
        {
            return archive.Entries
                .Where(e => !e.IsDirectory && e.Key != null && IsImageEntry(e.Key))
                .OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase);
        }

        private bool IsImageEntry(string entryKey)
        {
            if (entryKey.IsNullOrWhiteSpace())
            {
                return false;
            }

            // Skip system files and hidden directories
            var lowerKey = entryKey.ToLowerInvariant();
            if (IgnoredEntryPatterns.Any(p => lowerKey.Contains(p)))
            {
                return false;
            }

            var extension = Path.GetExtension(entryKey);
            return ImageExtensions.Contains(extension);
        }
    }
}
