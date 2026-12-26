using System;
using System.IO;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.MediaFiles
{
    public class ComicBookRead
    {
        public BookMetadataModel Metadata { get; set; }
        public ComicMediaInfoModel MediaInfo { get; set; }
    }

    public interface IComicBookReader
    {
        ComicBookRead Read(string path, bool withMediaInfo);
    }

    public class ComicBookReader : IComicBookReader
    {
        internal const long MaxEpubFileSize = 10L * 1024 * 1024 * 1024;
        private const long MaxMobiFileSize = 10L * 1024 * 1024 * 1024;

        private readonly IDiskProvider _diskProvider;
        private readonly IComicReadCache _comicReadCache;
        private readonly IEpubMetadataReader _epubMetadataReader;
        private readonly IMobiMetadataReader _mobiMetadataReader;
        private readonly IComicEbookInfoReader _comicEbookInfoReader;
        private readonly Logger _logger;

        public ComicBookReader(IDiskProvider diskProvider,
                               IComicReadCache comicReadCache,
                               IEpubMetadataReader epubMetadataReader,
                               IMobiMetadataReader mobiMetadataReader,
                               IComicEbookInfoReader comicEbookInfoReader,
                               Logger logger)
        {
            _diskProvider = diskProvider;
            _comicReadCache = comicReadCache;
            _epubMetadataReader = epubMetadataReader;
            _mobiMetadataReader = mobiMetadataReader;
            _comicEbookInfoReader = comicEbookInfoReader;
            _logger = logger;
        }

        public ComicBookRead Read(string path, bool withMediaInfo)
        {
            var epub = Path.GetExtension(path).Equals(".epub", StringComparison.OrdinalIgnoreCase);
            var full = epub ? "book" : $"book|{_comicReadCache.Version(Path.ChangeExtension(path, ".azw.res"))}|{_comicReadCache.Version(Path.ChangeExtension(path, ".azw6"))}";
            var part = withMediaInfo ? full : "book-metadata";

            if (_comicReadCache.TryGet<ComicBookRead>(path, full, out var read) || (!withMediaInfo && _comicReadCache.TryGet(path, part, out read)))
            {
                return read;
            }

            using var stream = Open(path);

            read = new ComicBookRead { Metadata = stream == null ? new BookMetadataModel() : epub ? _epubMetadataReader.Read(stream) : _mobiMetadataReader.Read(stream) };

            if (withMediaInfo)
            {
                stream?.Seek(0, SeekOrigin.Begin);
                read.MediaInfo = ReadMediaInfo(path, stream, epub);
            }

            if (stream != null)
            {
                _comicReadCache.Set(path, part, read);
            }

            return read;
        }

        private Stream Open(string path)
        {
            try
            {
                return _diskProvider.OpenReadStream(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Unable to open {0}", path);
                return null;
            }
        }

        private ComicMediaInfoModel ReadMediaInfo(string path, Stream stream, bool epub)
        {
            if (!ValidateFileSize(path, epub ? MaxEpubFileSize : MaxMobiFileSize, epub ? "EPUB" : "MOBI"))
            {
                return new ComicMediaInfoModel { SchemaRevision = ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION };
            }

            return epub ? _comicEbookInfoReader.ReadEpub(path, stream) : _comicEbookInfoReader.ReadMobi(path, stream);
        }

        private bool ValidateFileSize(string path, long maxBytes, string formatName)
        {
            try
            {
                var fileSize = _diskProvider.GetFileSize(path);

                if (fileSize > maxBytes)
                {
                    _logger.Warn("{0} file exceeds maximum allowed size of {1}: {2} ({3} bytes)", formatName, maxBytes.SizeSuffix(), path, fileSize);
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
