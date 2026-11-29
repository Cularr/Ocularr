using System;
using System.Threading;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Http;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.MediaCover
{
    public interface ICoverDownloader
    {
        bool Download(MediaCover cover, string path, object owner);
        void Resize(string path, string destination, int height);
        void EnsureResized(MediaCover cover, string path, Func<int, string> resizedPath, bool forceResize, object owner);
    }

    public class CoverDownloader : ICoverDownloader
    {
        // ImageSharp is slow on ARM (no hardware acceleration on mono yet)
        // So limit the number of concurrent resizing tasks
        private static readonly SemaphoreSlim Semaphore = new((int)Math.Ceiling(Environment.ProcessorCount / 2.0));

        private readonly IImageResizer _resizer;
        private readonly IHttpClient _httpClient;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public CoverDownloader(IImageResizer resizer, IHttpClient httpClient, IDiskProvider diskProvider, Logger logger)
        {
            _resizer = resizer;
            _httpClient = httpClient;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public bool Download(MediaCover cover, string path, object owner)
        {
            _logger.Info("Downloading {0} for {1} {2}", cover.CoverType, owner, cover.RemoteUrl);
            _httpClient.DownloadFile(cover.RemoteUrl, path);

            string contentType;

            using (var stream = _diskProvider.OpenReadStream(path))
            {
                contentType = stream == null ? null : ComicImageReader.GetMimeType(stream);
            }

            if (contentType != null)
            {
                return true;
            }

            _logger.Warn("Downloaded {0} for {1} is not an image, removing {2}", cover.CoverType, owner, cover.RemoteUrl);
            _diskProvider.DeleteFile(path);

            return false;
        }

        public void Resize(string path, string destination, int height)
        {
            try
            {
                Semaphore.Wait();

                _resizer.Resize(path, destination, height);
            }
            finally
            {
                Semaphore.Release();
            }
        }

        public void EnsureResized(MediaCover cover, string path, Func<int, string> resizedPath, bool forceResize, object owner)
        {
            int[] heights;

            switch (cover.CoverType)
            {
                default:
                    return;

                case MediaCoverTypes.Poster:
                case MediaCoverTypes.Headshot:
                    heights = new[] { 500, 250 };
                    break;

                case MediaCoverTypes.Banner:
                    heights = new[] { 70, 35 };
                    break;

                case MediaCoverTypes.Fanart:
                case MediaCoverTypes.Screenshot:
                    heights = new[] { 360, 180 };
                    break;
            }

            foreach (var height in heights)
            {
                var resizeFileName = resizedPath(height);

                if (forceResize || !_diskProvider.FileExists(resizeFileName) || _diskProvider.GetFileSize(resizeFileName) == 0)
                {
                    _logger.Debug("Resizing {0}-{1} for {2}", cover.CoverType, height, owner);

                    try
                    {
                        Resize(path, resizeFileName, height);
                    }
                    catch
                    {
                        _logger.Debug("Couldn't resize media cover {0}-{1} for {2}, using full size image instead.", cover.CoverType, height, owner);
                    }
                }
            }
        }
    }
}
