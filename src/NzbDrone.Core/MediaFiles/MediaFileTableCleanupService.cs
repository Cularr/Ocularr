using System;
using System.Collections.Generic;
using System.IO;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileTableCleanupService
    {
        void Clean(Series series, List<string> filesOnDisk);
    }

    public class MediaFileTableCleanupService : IMediaFileTableCleanupService
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public MediaFileTableCleanupService(IMediaFileService mediaFileService,
                                            Logger logger)
        {
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public void Clean(Series series, List<string> filesOnDisk)
        {
            var seriesFiles = _mediaFileService.GetFilesBySeries(series.Id);

            var filesOnDiskKeys = new HashSet<string>(filesOnDisk, PathEqualityComparer.Instance);

            foreach (var seriesFile in seriesFiles)
            {
                var workFile = seriesFile;
                var workFilePath = Path.Combine(series.Path, workFile.RelativePath);

                try
                {
                    if (!filesOnDiskKeys.Contains(workFilePath))
                    {
                        _logger.Debug("File [{0}] no longer exists on disk, removing from db", workFilePath);
                        _mediaFileService.Delete(seriesFile, DeleteMediaFileReason.MissingFromDisk);
                        continue;
                    }

                    if (workFile.Works.Value.Empty())
                    {
                        _logger.Debug("File [{0}] is not assigned to any chapters, removing from db", workFilePath);
                        _mediaFileService.Delete(workFile, DeleteMediaFileReason.NoLinkedChapters);
                        continue;
                    }

// var localEpsiode = _parsingService.GetLocalWork(workFile.Path, series);
//
//                    if (localEpsiode == null || chapters.Count != localEpsiode.Works.Count)
//                    {
//                        _logger.Debug("File [{0}] parsed chapters has changed, removing from db", workFile.Path);
//                        _mediaFileService.Delete(workFile);
//                        continue;
//                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to cleanup WorkFile in DB: {0}", workFile.Id);
                }
            }
        }
    }
}
