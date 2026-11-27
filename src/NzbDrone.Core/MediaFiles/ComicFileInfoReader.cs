using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicFileInfoReader
    {
        ComicMediaInfoModel GetComicInfo(string filename);
        ComicMediaInfoModel RefreshComicInfo(string filename, ComicMediaInfoModel previous);
        int? GetPageCount(string filename);
    }

    public class ComicFileInfoReader : IComicFileInfoReader
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IComicContainerInspector _comicContainerInspector;
        private readonly IComicArchiveService _comicArchiveService;
        private readonly IComicArchiveMetadataReader _comicArchiveMetadataReader;
        private readonly IComicTagReader _comicTagReader;
        private readonly IComicEbookInfoReader _comicEbookInfoReader;
        private readonly IComicReadCache _comicReadCache;
        private readonly IComicPdfReader _comicPdfReader;
        private readonly Logger _logger;

        public const int MINIMUM_COMIC_INFO_SCHEMA_REVISION = 1;
        public const int CURRENT_COMIC_INFO_SCHEMA_REVISION = 1;
        internal const long MaxEpubFileSize = 10L * 1024 * 1024 * 1024;
        private const long MaxMobiFileSize = 10L * 1024 * 1024 * 1024;

        private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "cbz", "cbr", "cb7", "cbt", "cba", "zip", "rar", "7z", "tar"
        };

        private static readonly HashSet<string> EpubExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "epub"
        };

        private static readonly HashSet<string> PdfExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "pdf"
        };

        private static readonly HashSet<string> MobiExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "mobi", "azw", "azw3"
        };

        public ComicFileInfoReader(
            IDiskProvider diskProvider,
            IComicContainerInspector comicContainerInspector,
            IComicArchiveService comicArchiveService,
            IComicArchiveMetadataReader comicArchiveMetadataReader,
            IComicTagReader comicTagReader,
            IComicEbookInfoReader comicEbookInfoReader,
            IComicReadCache comicReadCache,
            IComicPdfReader comicPdfReader,
            Logger logger)
        {
            _diskProvider = diskProvider;
            _comicContainerInspector = comicContainerInspector;
            _comicArchiveService = comicArchiveService;
            _comicArchiveMetadataReader = comicArchiveMetadataReader;
            _comicTagReader = comicTagReader;
            _comicEbookInfoReader = comicEbookInfoReader;
            _comicReadCache = comicReadCache;
            _comicPdfReader = comicPdfReader;
            _logger = logger;
        }

        public ComicMediaInfoModel GetComicInfo(string filename)
        {
            return RefreshComicInfo(filename, null);
        }

        public ComicMediaInfoModel RefreshComicInfo(string filename, ComicMediaInfoModel previous)
        {
            if (!_diskProvider.FileExists(filename) && !_diskProvider.FolderExists(filename))
            {
                throw new FileNotFoundException("Media file does not exist: " + filename);
            }

            try
            {
                _logger.Debug("Getting comic info from {0}", filename);
                var format = GetContainerFormat(filename);

                if (_diskProvider.FolderExists(filename))
                {
                    return GetComicInfoFromFolder(filename, previous);
                }

                if (ArchiveExtensions.Contains(format))
                {
                    return previous == null ? Cached(filename, () => GetComicInfoFromArchive(filename, null)) : GetComicInfoFromArchive(filename, previous);
                }

                if (PdfExtensions.Contains(format))
                {
                    return _comicPdfReader.Read(filename, true).MediaInfo.JsonClone();
                }

                if (EpubExtensions.Contains(format))
                {
                    if (!ValidateFileSize(filename, MaxEpubFileSize, "EPUB"))
                    {
                        return new ComicMediaInfoModel { SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION };
                    }

                    return _comicEbookInfoReader.ReadEpub(filename);
                }

                if (MobiExtensions.Contains(format))
                {
                    if (!ValidateFileSize(filename, MaxMobiFileSize, "MOBI"))
                    {
                        return new ComicMediaInfoModel { SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION };
                    }

                    return _comicEbookInfoReader.ReadMobi(filename);
                }

                _logger.Debug("Unsupported comic format: {0}", format);
                return new ComicMediaInfoModel { SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION };
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to parse comic info from file: {0}", filename);
                return null;
            }
        }

        public int? GetPageCount(string filename)
        {
            return GetComicInfo(filename)?.PageCount;
        }

        private ComicMediaInfoModel Cached(string filename, Func<ComicMediaInfoModel> read)
        {
            if (_comicReadCache.TryGet<ComicMediaInfoModel>(filename, "comicinfo", out var cached))
            {
                return cached.JsonClone();
            }

            var model = read();

            if (model.IsEncrypted || model.PageCount == 0 || model.ImageWidth > 0)
            {
                _comicReadCache.Set(filename, "comicinfo", model);
            }

            return model.JsonClone();
        }

        private ComicMediaInfoModel GetComicInfoFromArchive(string filename, ComicMediaInfoModel previous)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = GetContainerFormat(filename)
            };

            var metadata = _comicReadCache.ExtractMetadata(_comicArchiveMetadataReader, filename);

            if (metadata.IsEncrypted)
            {
                model.IsEncrypted = true;
                return model;
            }

            _comicTagReader.Apply(model, metadata);

            ComicPageSampler.SampleArchive(_comicReadCache, _comicArchiveService, filename, model, metadata.ComicInfo?.Pages, previous);
            _comicTagReader.ApplyBlackAndWhite(model, metadata.ComicInfo);

            return model;
        }

        private ComicMediaInfoModel GetComicInfoFromFolder(string folderPath, ComicMediaInfoModel previous)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = "folder"
            };

            var metadata = _comicArchiveMetadataReader.ExtractMetadata(folderPath);

            _comicTagReader.Apply(model, metadata);

            var imageFiles = _diskProvider.GetFiles(folderPath, true)
                .Where(ComicFolder.IsPage)
                .ToList();

            model.PageCount = imageFiles.Count;
            model.IsUpscaled |= imageFiles.Any(UpscaleParser.IsUpscaledPage);

            if (imageFiles.Count > 0 && !ComicPageSampler.Reuse(previous, model))
            {
                SampleFolderImages(imageFiles, model);
            }

            _comicTagReader.ApplyBlackAndWhite(model, metadata.ComicInfo);

            return model;
        }

        private void SampleFolderImages(List<string> imageFiles, ComicMediaInfoModel model)
        {
            imageFiles.Sort(ComicPageComparer.Instance);
            var samples = ComicPageSampler.Decode("folder", ComicPageSampler.ReadPages("folder", ComicPageSampler.GetSampleIndices(imageFiles.Count), idx => _diskProvider.OpenReadStream(imageFiles[idx])));

            ComicPageSampler.ProcessSamples(samples, model);
        }

        internal string GetContainerFormat(string filename)
        {
            var ext = Path.GetExtension(filename)?.ToLowerInvariant()?.TrimStart('.') ?? "unknown";

            try
            {
                var mimeType = _comicContainerInspector.GetMimeType(filename);

                if (mimeType != null)
                {
                    return mimeType switch
                    {
                        // Custom ebook definitions (from EbookDefinitions.cs)
                        "application/epub+zip" => "epub",
                        "application/x-mobipocket-ebook" => "mobi",
                        "application/vnd.amazon.ebook" => ext is "azw3" or "kf8" ? "azw3" : "mobi",
                        "application/vnd.comicbook+zip" => "cbz",
                        "application/vnd.comicbook-rar" => "cbr",
                        "application/x-cb7" => "cb7",

                        // Default definitions fallbacks
                        "application/zip" or "application/x-compressed" when ext == "cbz" => "cbz",
                        "application/zip" or "application/x-compressed" => "cbz",
                        "application/x-rar-compressed" when ext == "cbr" => "cbr",
                        "application/x-7z-compressed" when ext == "cb7" => "cb7",
                        "application/x-tar" => "cbt",
                        "application/pdf" => "pdf",
                        _ => ext.TrimStart('.')
                    };
                }
            }
            catch
            {
                // Fall back to extension
            }

            return ext;
        }

        private bool ValidateFileSize(string path, long maxBytes, string formatName)
        {
            try
            {
                var fileSize = _diskProvider.GetFileSize(path);

                if (fileSize > maxBytes)
                {
                    _logger.Warn("{0} file exceeds maximum allowed size of {1} GB: {2} ({3} bytes)", formatName, maxBytes / (1024 * 1024 * 1024), path, fileSize);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to check file size for {0}", path);
                return false;
            }
        }
    }
}
