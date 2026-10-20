using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpdateWorkFileService
    {
        void ChangeFileDateForFile(WorkFile workFile, Series series, List<Work> chapters);
    }

    public class UpdateWorkFileService : IUpdateWorkFileService,
                                            IHandle<SeriesScannedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public UpdateWorkFileService(IDiskProvider diskProvider,
                                        IConfigService configService,
                                        IMediaFileService mediaFileService,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public void ChangeFileDateForFile(WorkFile workFile, Series series, List<Work> chapters)
        {
            ChangeFileDate(workFile, series, chapters);
        }

        private bool ChangeFileDate(WorkFile workFile, Series series, List<Work> chapters)
        {
            var workFilePath = Path.Combine(series.Path, workFile.RelativePath);
            var releaseDateUtc = chapters.First().ReleaseDateUtc;

            if (!chapters.First().HasExactReleaseDate)
            {
                return false;
            }

            DateTime? localDate = _configService.FileDate switch
            {
                FileDateType.LocalReleaseDate => releaseDateUtc.Value.ToLocalTime(),

                // Intentionally pass UTC as local per user preference
                FileDateType.UtcReleaseDate => DateTime.SpecifyKind(releaseDateUtc.Value, DateTimeKind.Local),

                _ => null,
            };

            if (!localDate.HasValue)
            {
                return false;
            }

            var paths = _diskProvider.FolderExists(workFilePath) ? _diskProvider.GetContentFiles(workFilePath) : new List<string> { workFilePath };

            return paths.Select(path => ChangeFileDateToLocalDate(path, localDate.Value)).ToList().Any(changed => changed);
        }

        private bool ChangeFileDateToLocalDate(string filePath, DateTime localDate)
        {
            // FileGetLastWrite returns UTC; convert to local to compare
            var oldLastWrite = _diskProvider.FileGetLastWrite(filePath).ToLocalTime();

            if (OsInfo.IsNotWindows && localDate.ToUniversalTime() < DateTimeExtensions.EpochTime)
            {
                _logger.Debug("Setting date of file to 1970-01-01 as actual releasedate is before that time and will not be set properly");
                localDate = DateTimeExtensions.EpochTime.ToLocalTime();
            }

            if (!DateTime.Equals(localDate.WithoutTicks(), oldLastWrite.WithoutTicks()))
            {
                try
                {
                    // Preserve prior mtime subseconds per https://github.com/Ocularr/Ocularr/issues/7228
                    var mtime = localDate.WithTicksFrom(oldLastWrite);

                    _diskProvider.FileSetLastWriteTime(filePath, mtime);
                    _logger.Debug("Date of file [{0}] changed from '{1}' to '{2}'", filePath, oldLastWrite, mtime);

                    return true;
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to set date of file [" + filePath + "]");
                }
            }

            return false;
        }

        public void Handle(SeriesScannedEvent message)
        {
            if (_configService.FileDate == FileDateType.None)
            {
                return;
            }

            var workFiles = _mediaFileService.GetFilesBySeries(message.Series.Id);
            var updated = new List<WorkFile>();

            foreach (var workFile in workFiles)
            {
                if (ChangeFileDate(workFile, message.Series, workFile.Works.Value))
                {
                    updated.Add(workFile);
                }
            }

            if (updated.Any())
            {
                _logger.ProgressDebug("Changed file date for {0} files of {1} in {2}", updated.Count, workFiles.Count, message.Series.Title);
            }
            else
            {
                _logger.ProgressDebug("No file dates changed for {0}", message.Series.Title);
            }
        }
    }
}
