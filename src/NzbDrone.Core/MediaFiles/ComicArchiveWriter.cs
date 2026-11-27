using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MetronInfo;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicArchiveWriter
    {
        void WriteMetadata(string archivePath, ComicInfoModel comicInfo, MetronInfoModel metronInfo);
        bool CanWrite(string archivePath);
    }

    public class ComicArchiveWriter : IComicArchiveWriter
    {
        private readonly IComicInfoXmlWriter _comicInfoXmlWriter;
        private readonly IMetronInfoXmlWriter _metronInfoXmlWriter;
        private readonly IDiskProvider _diskProvider;
        private readonly IComicContainerInspector _comicContainerInspector;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly Logger _logger;

        private static readonly HashSet<string> WritableMetadataEntryNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "ComicInfo.xml", "MetronInfo.xml"
        };

        public ComicArchiveWriter(
            IComicInfoXmlWriter comicInfoXmlWriter,
            IMetronInfoXmlWriter metronInfoXmlWriter,
            IDiskProvider diskProvider,
            IComicContainerInspector comicContainerInspector,
            IMediaFileAttributeService mediaFileAttributeService,
            Logger logger)
        {
            _comicInfoXmlWriter = comicInfoXmlWriter;
            _metronInfoXmlWriter = metronInfoXmlWriter;
            _diskProvider = diskProvider;
            _comicContainerInspector = comicContainerInspector;
            _mediaFileAttributeService = mediaFileAttributeService;
            _logger = logger;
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

            if (!_comicContainerInspector.IsZip(archivePath))
            {
                _logger.Debug("Archive is not a zip container and does not support metadata writing: {0}", archivePath);
                return false;
            }

            return true;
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

            var partial = ComicArchiveEntries.GetPartialPath(archivePath);

            try
            {
                File.Copy(archivePath, partial);

                bool hasDuplicateNames;

                using (var stream = new FileStream(partial, FileMode.Open, FileAccess.ReadWrite))
                using (var zipFile = new ICSharpCode.SharpZipLib.Zip.ZipFile(stream))
                {
                    var existingEntries = zipFile.Cast<ICSharpCode.SharpZipLib.Zip.ZipEntry>().ToList();
                    hasDuplicateNames = existingEntries.GroupBy(e => e.Name).Any(g => g.Count() > 1);

                    if (!hasDuplicateNames)
                    {
                        zipFile.BeginUpdate(new ICSharpCode.SharpZipLib.Zip.DiskArchiveStorage(zipFile, ICSharpCode.SharpZipLib.Zip.FileUpdateMode.Direct));
                        existingEntries.Where(e => IsReplaced(e.Name, entries)).ToList().ForEach(e => zipFile.Delete(e));
                        entries.ForEach(e => zipFile.Add(new ZipXmlDataSource(e.Xml), e.Name, ICSharpCode.SharpZipLib.Zip.CompressionMethod.Deflated));
                        zipFile.CommitUpdate();
                    }
                }

                if (hasDuplicateNames)
                {
                    RewriteArchive(archivePath, partial, entries);
                }

                _mediaFileAttributeService.SetFilePermissions(partial);
                _diskProvider.ReplaceFile(partial, archivePath);

                _logger.Debug("Successfully wrote {0} to archive: {1}", names, archivePath);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to write {0} to archive: {1}", names, archivePath);

                if (_diskProvider.FileExists(partial))
                {
                    _diskProvider.DeleteFile(partial);
                }

                if (ex is ICSharpCode.SharpZipLib.Zip.ZipException)
                {
                    throw new InvalidDataException(ex.Message, ex);
                }

                throw;
            }
        }

        private static bool IsReplaced(string entryName, List<ArchiveXml> entries)
        {
            return entries.Any(x => string.Equals(ComicArchiveEntries.GetEntryFileName(entryName), x.Name, StringComparison.OrdinalIgnoreCase));
        }

        private void RewriteArchive(string archivePath, string partial, List<ArchiveXml> entries)
        {
            using var source = System.IO.Compression.ZipFile.OpenRead(archivePath);
            using var target = new System.IO.Compression.ZipArchive(_diskProvider.OpenWriteStream(partial), System.IO.Compression.ZipArchiveMode.Create);
            target.Comment = source.Comment;

            foreach (var entry in source.Entries.Where(e => !IsReplaced(e.FullName, entries)))
            {
                var copy = target.CreateEntry(entry.FullName, ComicArchiveEntries.IsImageEntry(entry.FullName) ? System.IO.Compression.CompressionLevel.NoCompression : System.IO.Compression.CompressionLevel.Optimal);
                copy.LastWriteTime = entry.LastWriteTime;

                using var input = entry.Open();
                using var output = copy.Open();
                input.CopyTo(output);
            }

            foreach (var (name, xml) in entries)
            {
                using var writer = new StreamWriter(target.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal).Open());
                writer.Write(xml);
            }
        }

        private void WriteFolderXml(string folder, string fileName, string xmlContent)
        {
            var target = Path.Combine(folder, fileName);
            var partial = ComicArchiveEntries.GetPartialPath(target);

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

        private sealed record ArchiveXml(string Name, string Xml);
    }
}
