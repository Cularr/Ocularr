using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation
{
    public interface IAggregationService
    {
        LocalWork Augment(LocalWork localWork, DownloadClientItem downloadClientItem);
    }

    public class AggregationService : IAggregationService
    {
        private readonly IEnumerable<IAggregateLocalWork> _augmenters;
        private readonly IDiskProvider _diskProvider;
        private readonly IComicFileInfoReader _comicFileInfoReader;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public AggregationService(IEnumerable<IAggregateLocalWork> augmenters,
                                 IDiskProvider diskProvider,
                                 IComicFileInfoReader comicFileInfoReader,
                                 IConfigService configService,
                                 Logger logger)
        {
            _augmenters = augmenters.OrderBy(a => a.Order).ToList();
            _diskProvider = diskProvider;
            _comicFileInfoReader = comicFileInfoReader;
            _configService = configService;
            _logger = logger;
        }

        public LocalWork Augment(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var isMediaFile = _diskProvider.IsMediaPath(localWork.Path);

            if (isMediaFile && (!localWork.ExistingFile || _configService.EnableMediaInfo))
            {
                localWork.MediaInfo = _comicFileInfoReader.GetComicInfo(localWork.Path);
            }

            if (localWork.DownloadClientChapterInfo == null &&
                localWork.FolderChapterInfo == null &&
                localWork.FileChapterInfo == null &&
                localWork.MediaInfo?.Number == null &&
                !localWork.Evidence.HasOverrides() &&
                localWork.Works.Empty())
            {
                if (isMediaFile)
                {
                    throw new AugmentingFailedException("Unable to parse chapter info from path: {0}", localWork.Path);
                }
            }

            localWork.Size = _diskProvider.GetMediaSize(localWork.Path);
            localWork.SceneName = localWork.SceneSource ? SceneNameCalculator.GetSceneName(localWork) : null;

            foreach (var augmenter in _augmenters)
            {
                try
                {
                    augmenter.Aggregate(localWork, downloadClientItem);
                }
                catch (Exception ex)
                {
                    var message = $"Unable to augment information for file: '{localWork.Path}'. Series: {localWork.Series} Error: {ex.Message}";

                    _logger.Warn(ex, message);
                }
            }

            return localWork;
        }
    }
}
