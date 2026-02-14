using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IUpdateComicInfo
    {
        bool Update(ChapterFile chapterFile, Series series);
        bool UpdateComicInfo(ChapterFile chapterFile, Series series);
    }

    public class UpdateComicInfoService : IUpdateComicInfo, IHandle<SeriesScannedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IComicFileInfoReader _comicFileInfoReader;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public UpdateComicInfoService(
            IDiskProvider diskProvider,
            IMediaFileService mediaFileService,
            IComicFileInfoReader comicFileInfoReader,
            IConfigService configService,
            Logger logger)
        {
            _diskProvider = diskProvider;
            _mediaFileService = mediaFileService;
            _comicFileInfoReader = comicFileInfoReader;
            _configService = configService;
            _logger = logger;
        }

        public void Handle(SeriesScannedEvent message)
        {
            if (!_configService.EnableMediaInfo)
            {
                _logger.Debug("ComicInfo is disabled");
                return;
            }

            var allMediaFiles = _mediaFileService.GetFilesBySeries(message.Series.Id);
            var filteredMediaFiles = allMediaFiles.Where(c =>
                c.MediaInfo == null ||
                c.MediaInfo.SchemaRevision < ComicFileInfoReader.MINIMUM_COMIC_INFO_SCHEMA_REVISION).ToList();

            foreach (var mediaFile in filteredMediaFiles)
            {
                UpdateComicInfo(mediaFile, message.Series);
            }
        }

        public bool Update(ChapterFile chapterFile, Series series)
        {
            if (!_configService.EnableMediaInfo)
            {
                _logger.Debug("ComicInfo is disabled");
                return false;
            }

            return UpdateComicInfo(chapterFile, series);
        }

        public bool UpdateComicInfo(ChapterFile chapterFile, Series series)
        {
            var path = chapterFile.Path.IsNotNullOrWhiteSpace() ? chapterFile.Path : Path.Combine(series.Path, chapterFile.RelativePath);

            if (!_diskProvider.FileExists(path) && !_diskProvider.FolderExists(path))
            {
                _logger.Debug("Can't update ComicInfo because '{0}' does not exist", path);
                return false;
            }

            var updatedMediaInfo = _comicFileInfoReader.GetComicInfo(path);

            if (updatedMediaInfo == null)
            {
                return false;
            }

            chapterFile.MediaInfo = updatedMediaInfo;

            if (chapterFile.Id != 0)
            {
                _mediaFileService.Update(chapterFile);
            }

            _logger.Debug("Updated ComicInfo for '{0}'", path);

            return true;
        }
    }
}
