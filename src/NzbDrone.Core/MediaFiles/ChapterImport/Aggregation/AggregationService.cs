using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation
{
    public interface IAggregationService
    {
        LocalChapter Augment(LocalChapter localChapter, DownloadClientItem downloadClientItem);
    }

    public class AggregationService : IAggregationService
    {
        private readonly IEnumerable<IAggregateLocalChapter> _augmenters;
        private readonly IDiskProvider _diskProvider;
        private readonly IVideoFileInfoReader _videoFileInfoReader;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public AggregationService(IEnumerable<IAggregateLocalChapter> augmenters,
                                 IDiskProvider diskProvider,
                                 IVideoFileInfoReader videoFileInfoReader,
                                 IConfigService configService,
                                 Logger logger)
        {
            _augmenters = augmenters.OrderBy(a => a.Order).ToList();
            _diskProvider = diskProvider;
            _videoFileInfoReader = videoFileInfoReader;
            _configService = configService;
            _logger = logger;
        }

        public LocalChapter Augment(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var isMediaFile = MediaFileExtensions.Extensions.Contains(Path.GetExtension(localChapter.Path));

            if (localChapter.DownloadClientChapterInfo == null &&
                localChapter.FolderChapterInfo == null &&
                localChapter.FileChapterInfo == null)
            {
                if (isMediaFile)
                {
                    throw new AugmentingFailedException("Unable to parse chapter info from path: {0}", localChapter.Path);
                }
            }

            localChapter.Size = _diskProvider.GetFileSize(localChapter.Path);
            localChapter.SceneName = localChapter.SceneSource ? SceneNameCalculator.GetSceneName(localChapter) : null;

            if (isMediaFile && (!localChapter.ExistingFile || _configService.EnableMediaInfo))
            {
                localChapter.MediaInfo = _videoFileInfoReader.GetMediaInfo(localChapter.Path);
            }

            foreach (var augmenter in _augmenters)
            {
                try
                {
                    augmenter.Aggregate(localChapter, downloadClientItem);
                }
                catch (Exception ex)
                {
                    var message = $"Unable to augment information for file: '{localChapter.Path}'. Series: {localChapter.Series} Error: {ex.Message}";

                    _logger.Warn(ex, message);
                }
            }

            return localChapter;
        }
    }
}
