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
        bool Update(WorkFile workFile, Series series);
        bool UpdateComicInfo(WorkFile workFile, Series series);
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

        public bool Update(WorkFile workFile, Series series)
        {
            if (!_configService.EnableMediaInfo)
            {
                _logger.Debug("ComicInfo is disabled");
                return false;
            }

            return UpdateComicInfo(workFile, series);
        }

        public bool UpdateComicInfo(WorkFile workFile, Series series)
        {
            var path = workFile.Path.IsNotNullOrWhiteSpace() ? workFile.Path : Path.Combine(series.Path, workFile.RelativePath);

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

            workFile.MediaInfo = updatedMediaInfo;

            if (workFile.Id != 0)
            {
                _mediaFileService.Update(workFile);
            }

            _logger.Debug("Updated ComicInfo for '{0}'", path);

            return true;
        }
    }
}
