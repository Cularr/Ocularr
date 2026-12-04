using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;
using SharpCompress.Archives;
using SharpCompress.Common;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Tokens;
using VersOne.Epub;
using VersOne.Epub.Schema;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicCbzPageWriter
    {
        bool CanWritePages(string path);
        int WritePages(string path, ZipArchive zip, long maxBytes);
    }

    public class ComicCbzPageWriter : IComicCbzPageWriter
    {
        private const int MaxFolderDepth = 32;

        private static readonly HashSet<string> ConvertibleExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".cbr", ".rar", ".cb7", ".7z", ".cbt", ".tar", ".pdf", ".epub", ComicFolder.Extension
        };

        private static readonly string[] CopiedMetadataEntryNames = { "ComicInfo.xml", "MetronInfo.xml", "Comicbook.xml", "CoMet.xml" };

        private readonly IComicArchiveService _comicArchiveService;
        private readonly IComicInfoXmlWriter _comicInfoXmlWriter;
        private readonly IDiskProvider _diskProvider;
        private readonly IComicContainerInspector _comicContainerInspector;
        private readonly IComicPdfReader _comicPdfReader;
        private readonly IComicPdfPageImages _comicPdfPageImages;
        private readonly Logger _logger;

        public ComicCbzPageWriter(IComicArchiveService comicArchiveService,
                                  IComicInfoXmlWriter comicInfoXmlWriter,
                                  IDiskProvider diskProvider,
                                  IComicContainerInspector comicContainerInspector,
                                  IComicPdfReader comicPdfReader,
                                  IComicPdfPageImages comicPdfPageImages,
                                  Logger logger)
        {
            _comicArchiveService = comicArchiveService;
            _comicInfoXmlWriter = comicInfoXmlWriter;
            _diskProvider = diskProvider;
            _comicContainerInspector = comicContainerInspector;
            _comicPdfReader = comicPdfReader;
            _comicPdfPageImages = comicPdfPageImages;
            _logger = logger;
        }

        public bool CanWritePages(string path)
        {
            if (_diskProvider.FolderExists(path))
            {
                return GetSafeFolderFiles(path)?.All(ComicFolder.IsContent) == true;
            }

            return _diskProvider.FileExists(path) &&
                   ConvertibleExtensions.Contains(Path.GetExtension(path)) &&
                   !_comicContainerInspector.IsZip(path);
        }

        public int WritePages(string path, ZipArchive zip, long maxBytes)
        {
            var output = new ZipOutput(zip, maxBytes);

            if (_diskProvider.FolderExists(path))
            {
                return WriteFolder(path, output);
            }

            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".pdf" => WritePdf(path, output),
                ".epub" => WriteEpub(path, output),
                _ => CopyToZip(path, output.Zip, output.MaxBytes)
            };
        }

        public int CopyToZip(string archivePath, ZipArchive target, long maxBytes)
        {
            using var archive = _comicArchiveService.OpenArchive(archivePath) ?? throw new InvalidDataException($"Unable to open archive: {archivePath}");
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

            var images = files.Where(e => ComicArchiveEntries.IsImageEntry(e.Key)).ToList();
            var metadata = files.Where(e => CopiedMetadataEntryNames.Contains(ComicArchiveEntries.GetEntryFileName(e.Key), StringComparer.OrdinalIgnoreCase)).ToList();
            var names = images.Select(e => GetPlainEntryName(e.Key)).ToList();
            var unknown = files.Where(e => !ComicArchiveEntries.IsImageEntry(e.Key) &&
                                           !metadata.Contains(e) &&
                                           !ComicArchiveEntries.IsIgnoredEntry(e.Key) &&
                                           !ComicArchiveEntries.GetEntryFileName(e.Key).StartsWith('.'));

            if (unknown.Any() ||
                names.Any(n => n == null) ||
                metadata.GroupBy(e => ComicArchiveEntries.GetEntryFileName(e.Key), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1) ||
                names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count ||
                images.Any(e => e.Size > ComicImageReader.MaxImageBytes) ||
                metadata.Any(e => e.Size > ComicArchiveEntries.MaxXmlEntryBytes) ||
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
                wanted[entry.Key] = new ArchiveEntryDestination(CopiedMetadataEntryNames.First(n => n.Equals(ComicArchiveEntries.GetEntryFileName(entry.Key), StringComparison.OrdinalIgnoreCase)), false);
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
                written = ArchiveLimits.Copy(input, output, written, maxBytes, copy.IsPage ? ComicImageReader.MaxImageBytes : ComicArchiveEntries.MaxXmlEntryBytes);
                pages += copy.IsPage ? 1 : 0;
            }

            foreach (var (entry, open) in ArchiveLimits.InOrder(archive))
            {
                Copy(entry, open);
            }

            return wanted.Count == 0 ? pages : 0;
        }

        private static string GetPlainEntryName(string entryKey)
        {
            var name = entryKey.Replace('\\', '/');

            return ArchiveLimits.GetSafeSegments(entryKey) is { } segments && string.Join('/', segments) == name ? name : null;
        }

        private int WriteFolder(string folder, ZipOutput output)
        {
            var files = GetSafeFolderFiles(folder);

            if (files == null || files.Sum(_diskProvider.GetFileSize) > output.MaxBytes)
            {
                return 0;
            }

            var pages = 0;

            foreach (var file in files.OrderBy(f => f, ComicPageComparer.Instance))
            {
                var name = folder.GetRelativePath(file).Replace('\\', '/');
                var isPage = ComicArchiveEntries.IsImageEntry(name);

                using var source = _diskProvider.OpenReadStream(file);
                WriteEntry(output, name, source, isPage);

                pages += isPage ? 1 : 0;
            }

            return pages;
        }

        private static List<string> GetSafeFolderFiles(string folder)
        {
            var files = new List<string>();
            var entries = 0;
            var pending = new Stack<DirectoryVisit>();
            pending.Push(new DirectoryVisit(new DirectoryInfo(folder), 0));

            while (pending.Count > 0)
            {
                var (directory, depth) = pending.Pop();

                if (depth > MaxFolderDepth || directory.LinkTarget != null || directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    return null;
                }

                foreach (var entry in directory.EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, RecurseSubdirectories = false }))
                {
                    if (++entries > ArchiveLimits.MaxEntries || entry.LinkTarget != null || entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        return null;
                    }

                    if (entry is DirectoryInfo child)
                    {
                        pending.Push(new DirectoryVisit(child, depth + 1));
                    }
                    else if (entry is FileInfo file && ComicFolder.IsContent(file.FullName) && file.Length <= ComicImageReader.MaxImageBytes)
                    {
                        files.Add(file.FullName);
                    }
                    else if (ComicFolder.IsContent(entry.FullName))
                    {
                        return null;
                    }
                    else
                    {
                        files.Add(entry.FullName);
                    }
                }
            }

            return files;
        }

        private int WritePdf(string path, ZipOutput output)
        {
            return _comicPdfReader.Open(path, (document, safe) => safe ? WritePdfPages(document, output) : 0);
        }

        private int WritePdfPages(PdfDocument document, ZipOutput output)
        {
            var digits = GetPageNumberDigits(document.NumberOfPages);

            for (var number = 1; number <= document.NumberOfPages; number++)
            {
                var image = _comicPdfPageImages.GetLosslessPageImage(document.GetPage(number), token => token is IndirectReferenceToken reference ? document.Structure.GetObject(reference.Data).Data : token);

                if (image == null)
                {
                    return 0;
                }

                WriteNumberedPage(output, number, digits, image.Value.Data, image.Value.Extension);
            }

            WriteComicInfo(output, new ComicInfoModel
            {
                Title = document.Information.Title.IsNotNullOrWhiteSpace() ? document.Information.Title : null,
                Writer = document.Information.Author.IsNotNullOrWhiteSpace() ? document.Information.Author : null
            });

            return document.NumberOfPages;
        }

        private int WriteEpub(string path, ZipOutput output)
        {
            using var stream = _diskProvider.OpenReadStream(path);

            if (!ComicEpubLayout.IsWithinLimits(stream, output.MaxBytes))
            {
                return 0;
            }

            stream.Position = 0;
            using var epub = EpubReader.OpenBook(stream);
            var readingOrder = epub.GetReadingOrder();
            var styles = epub.Content?.Css?.Local ?? [];
            var pages = ComicEpubLayout.GetImageOnlyPages(epub.Content?.Images?.Local, readingOrder, styles);
            var otherDocuments = epub.Content?.Html?.Local?.Where(h => h != epub.Content.NavigationHtmlFile && !readingOrder.Any(r => r.FilePath == h.FilePath));

            if (pages == null || otherDocuments?.Any() == true)
            {
                return 0;
            }

            var digits = GetPageNumberDigits(pages.Count);

            for (var i = 0; i < pages.Count; i++)
            {
                using var source = pages[i].GetContentStream();
                WriteEntry(output, (i + 1).ToString().PadLeft(digits, '0') + Path.GetExtension(pages[i].FilePath).ToLowerInvariant(), source, true);
            }

            WriteComicInfo(output, new ComicInfoModel
            {
                Title = epub.Title.IsNotNullOrWhiteSpace() ? epub.Title : null,
                Writer = epub.AuthorList?.Count > 0 ? string.Join(", ", epub.AuthorList) : null,
                LanguageISO = epub.Schema?.Package?.Metadata?.Languages?.FirstOrDefault()?.Language,
                Manga = epub.Schema?.Package?.Spine?.PageProgressionDirection == EpubPageProgressionDirection.RIGHT_TO_LEFT ? "YesAndRightToLeft" : null
            });

            return pages.Count;
        }

        private void WriteComicInfo(ZipOutput output, ComicInfoModel comicInfo)
        {
            if (comicInfo.Title == null && comicInfo.Writer == null && comicInfo.LanguageISO == null && comicInfo.Manga == null)
            {
                return;
            }

            using var source = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(_comicInfoXmlWriter.Write(comicInfo)));
            WriteEntry(output, "ComicInfo.xml", source, false);
        }

        private static int GetPageNumberDigits(int pages)
        {
            return Math.Max(3, pages.ToString().Length);
        }

        private static void WriteNumberedPage(ZipOutput output, int number, int digits, byte[] data, string extension)
        {
            using var source = new MemoryStream(data);
            WriteEntry(output, number.ToString().PadLeft(digits, '0') + extension.ToLowerInvariant(), source, true);
        }

        private static void WriteEntry(ZipOutput output, string name, Stream source, bool isPage)
        {
            using var destination = output.Zip.CreateEntry(name, isPage ? CompressionLevel.NoCompression : CompressionLevel.Optimal).Open();
            output.Written = ArchiveLimits.Copy(source, destination, output.Written, output.MaxBytes, isPage ? ComicImageReader.MaxImageBytes : ArchiveLimits.MaxTextEntryBytes);
        }

        private sealed class ZipOutput
        {
            public ZipOutput(ZipArchive zip, long maxBytes)
            {
                Zip = zip;
                MaxBytes = maxBytes;
            }

            public ZipArchive Zip { get; }
            public long MaxBytes { get; }
            public long Written { get; set; }
        }

        private sealed record ArchiveEntryDestination(string Name, bool IsPage);

        private sealed record DirectoryVisit(DirectoryInfo Directory, int Depth);
    }
}
