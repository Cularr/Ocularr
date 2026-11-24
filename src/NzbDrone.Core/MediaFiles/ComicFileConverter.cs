using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Tokens;
using VersOne.Epub;
using VersOne.Epub.Schema;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicFileConverter
    {
        void ConvertImported(WorkFile workFile, Series series);
        string ConvertToCbz(string path);
    }

    public class ComicFileConverter : IComicFileConverter, IExecute<ConvertSeriesFilesCommand>
    {
        private const string CbzExtension = ".cbz";
        private const long MaxConvertedBytes = 4L * 1024 * 1024 * 1024;
        private const long MinFreeSpaceBytes = 100L * 1024 * 1024;
        private const int MaxFolderDepth = 32;

        private static readonly HashSet<string> ConvertibleExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".cbr", ".rar", ".cb7", ".7z", ".cbt", ".tar", ".pdf", ".epub", ComicFolder.Extension
        };

        private readonly IComicArchiveService _comicArchiveService;
        private readonly IComicInfoXmlWriter _comicInfoXmlWriter;
        private readonly IUpdateComicInfo _updateComicInfo;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly ISeriesService _seriesService;
        private readonly IComicTagService _comicTagService;
        private readonly ILinkedWorkFileService _linkedWorkFileService;
        private readonly IConfigService _configService;
        private readonly IDiskProvider _diskProvider;
        private readonly IComicPdfReader _comicPdfReader;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ComicFileConverter(IComicArchiveService comicArchiveService,
                                  IComicInfoXmlWriter comicInfoXmlWriter,
                                  IUpdateComicInfo updateComicInfo,
                                  IMediaFileAttributeService mediaFileAttributeService,
                                  IRecycleBinProvider recycleBinProvider,
                                  IMediaFileService mediaFileService,
                                  ISeriesService seriesService,
                                  IComicTagService comicTagService,
                                  ILinkedWorkFileService linkedWorkFileService,
                                  IConfigService configService,
                                  IDiskProvider diskProvider,
                                  IComicPdfReader comicPdfReader,
                                  IEventAggregator eventAggregator,
                                  Logger logger)
        {
            _comicArchiveService = comicArchiveService;
            _comicInfoXmlWriter = comicInfoXmlWriter;
            _updateComicInfo = updateComicInfo;
            _mediaFileAttributeService = mediaFileAttributeService;
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _seriesService = seriesService;
            _comicTagService = comicTagService;
            _linkedWorkFileService = linkedWorkFileService;
            _configService = configService;
            _diskProvider = diskProvider;
            _comicPdfReader = comicPdfReader;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void ConvertImported(WorkFile workFile, Series series)
        {
            if (!_configService.ConvertToCbz)
            {
                return;
            }

            try
            {
                Convert(workFile, series);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to convert {0} to CBZ", workFile.RelativePath);
            }
        }

        public string ConvertToCbz(string path)
        {
            path = Path.TrimEndingDirectorySeparator(path);

            var isFolder = _diskProvider.FolderExists(path);
            var destination = isFolder && !Path.GetExtension(path).Equals(ComicFolder.Extension, StringComparison.OrdinalIgnoreCase)
                ? path + CbzExtension
                : Path.ChangeExtension(path, CbzExtension);
            var partial = ComicArchiveService.GetPartialPath(destination);

            try
            {
                if (!CanConvert(path))
                {
                    return null;
                }

                if (_diskProvider.MediaExists(destination))
                {
                    _logger.Warn("Unable to convert {0}, {1} already exists", path, destination);
                    return null;
                }

                var maxBytes = GetMaxBytes(Path.GetDirectoryName(destination));

                if (maxBytes <= 0)
                {
                    _logger.Warn("Unable to convert {0}, not enough free space", path);
                    return null;
                }

                int pages;

                using (var stream = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    pages = WritePages(path, new ZipOutput(zip, maxBytes));
                }

                if (pages == 0 || CountPages(partial) != pages)
                {
                    _logger.Debug("Not converting {0}, its pages can't be copied without changing them", path);
                    _diskProvider.DeleteFile(partial);
                    return null;
                }

                _diskProvider.FileSetLastWriteTime(partial, isFolder ? _diskProvider.FolderGetLastWrite(path) : _diskProvider.FileGetLastWrite(path));
                _mediaFileAttributeService.SetFilePermissions(partial);
                _diskProvider.MoveFile(partial, destination);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to convert {0} to CBZ", path);

                if (_diskProvider.FileExists(partial))
                {
                    _diskProvider.DeleteFile(partial);
                }

                return null;
            }

            _logger.Info("Converted {0} to {1}", path, destination);

            return destination;
        }

        public void Execute(ConvertSeriesFilesCommand message)
        {
            foreach (var seriesId in message.SeriesIds)
            {
                var series = _seriesService.GetSeries(seriesId);
                var converted = new List<RenamedWorkFile>();
                var relinked = new List<RelinkedFile>();

                _logger.ProgressInfo("Converting files in series: {0}", series.Title);

                foreach (var workFile in _mediaFileService.GetFilesBySeries(seriesId))
                {
                    var previousRelativePath = workFile.RelativePath;
                    var previousPath = Path.Combine(series.Path, previousRelativePath);
                    List<WorkFile> copies;

                    try
                    {
                        copies = _linkedWorkFileService.FindCopies(workFile);

                        if (!Convert(workFile, series))
                        {
                            continue;
                        }

                        _mediaFileService.Update(workFile);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Unable to convert {0} to CBZ", previousPath);
                        continue;
                    }

                    try
                    {
                        _comicTagService.WriteTags(workFile, false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to write tags for {0}", workFile.RelativePath);
                    }

                    foreach (var copy in copies)
                    {
                        try
                        {
                            var copySeries = _seriesService.GetSeries(copy.SeriesId);
                            var renamed = new RenamedWorkFile
                            {
                                WorkFile = copy,
                                PreviousRelativePath = copy.RelativePath,
                                PreviousPath = Path.Combine(copySeries.Path, copy.RelativePath)
                            };

                            if (_linkedWorkFileService.Relink(workFile, Path.Combine(series.Path, workFile.RelativePath), copy, CbzExtension) &&
                                copy.RelativePath != renamed.PreviousRelativePath)
                            {
                                relinked.Add(new RelinkedFile(copySeries, renamed));
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.Warn(ex, "Unable to relink {0} to {1}", copy, workFile.RelativePath);
                        }
                    }

                    converted.Add(new RenamedWorkFile
                    {
                        WorkFile = workFile,
                        PreviousRelativePath = previousRelativePath,
                        PreviousPath = previousPath
                    });

                    _eventAggregator.PublishEvent(new WorkFileRenamedEvent(series, workFile, previousPath));
                }

                if (converted.Any())
                {
                    _eventAggregator.PublishEvent(new SeriesRenamedEvent(series, converted));
                }

                foreach (var group in relinked.GroupBy(r => r.Series.Id))
                {
                    _eventAggregator.PublishEvent(new SeriesRenamedEvent(group.First().Series, group.Select(r => r.Renamed).ToList()));
                }

                _logger.ProgressInfo("Converted {0} files in series: {1}", converted.Count, series.Title);
            }
        }

        private bool Convert(WorkFile workFile, Series series)
        {
            var path = Path.Combine(series.Path, workFile.RelativePath);
            var destination = ConvertToCbz(path);

            if (destination == null)
            {
                return false;
            }

            var originalFiles = CountOriginalFiles(path);

            try
            {
                var rootFolder = _diskProvider.GetParentFolder(series.Path);
                _recycleBinProvider.DeleteMedia(path, rootFolder.GetRelativePath(_diskProvider.GetParentFolder(path)));
            }
            catch (Exception ex)
            {
                if (CountOriginalFiles(path) == originalFiles)
                {
                    _diskProvider.DeleteFile(destination);
                    throw;
                }

                _logger.Warn(ex, "Original of {0} was only partly removed", destination);
            }

            workFile.RelativePath = series.Path.GetRelativePath(destination);
            workFile.Path = destination;

            try
            {
                workFile.Size = _diskProvider.GetFileSize(destination);

                if (!_updateComicInfo.Update(workFile, series))
                {
                    workFile.MediaInfo = null;
                }
            }
            catch (Exception ex)
            {
                workFile.MediaInfo = null;
                _logger.Warn(ex, "Unable to read converted file {0}", destination);
            }

            return true;
        }

        private int CountOriginalFiles(string path)
        {
            if (_diskProvider.FolderExists(path))
            {
                return _diskProvider.GetContentFiles(path).Count;
            }

            return _diskProvider.FileExists(path) ? 1 : 0;
        }

        private bool CanConvert(string path)
        {
            if (_diskProvider.FolderExists(path))
            {
                return GetSafeFolderFiles(path)?.All(ComicFolder.IsContent) == true;
            }

            return _diskProvider.FileExists(path) &&
                   ConvertibleExtensions.Contains(Path.GetExtension(path)) &&
                   !ComicContainerInspector.IsZip(path);
        }

        private long GetMaxBytes(string folder)
        {
            var free = _diskProvider.GetAvailableSpace(folder);
            var reserve = Math.Max(MinFreeSpaceBytes, _configService.MinimumFreeSpaceWhenImporting * 1024L * 1024L);

            return free.HasValue ? Math.Min(MaxConvertedBytes, free.Value - reserve) : MaxConvertedBytes;
        }

        private int WritePages(string path, ZipOutput output)
        {
            if (_diskProvider.FolderExists(path))
            {
                return WriteFolder(path, output);
            }

            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".pdf" => WritePdf(path, output),
                ".epub" => WriteEpub(path, output),
                _ => _comicArchiveService.CopyToZip(path, output.Zip, output.MaxBytes)
            };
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
                var isPage = ComicArchiveService.IsImageEntry(name);

                using var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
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
                var image = ComicPdfLayout.GetLosslessPageImage(document.GetPage(number), token => token is IndirectReferenceToken reference ? document.Structure.GetObject(reference.Data).Data : token);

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
            if (!ComicEpubLayout.IsWithinLimits(path, output.MaxBytes))
            {
                return 0;
            }

            using var epub = EpubReader.OpenBook(path);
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

        private static int CountPages(string path)
        {
            using var zip = ZipFile.OpenRead(path);

            return zip.Entries.Count(e => ComicArchiveService.IsImageEntry(e.FullName));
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

        private sealed record DirectoryVisit(DirectoryInfo Directory, int Depth);

        private sealed record RelinkedFile(Series Series, RenamedWorkFile Renamed);
    }
}
