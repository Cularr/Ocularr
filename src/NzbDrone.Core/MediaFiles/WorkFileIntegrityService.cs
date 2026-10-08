using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IWorkFileIntegrityService
    {
        List<string> GetDamagedFiles();
    }

    public class WorkFileIntegrityService : IWorkFileIntegrityService, IExecute<CheckWorkFileIntegrityCommand>
    {
        private readonly ISeriesService _seriesService;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly IComicArchiveService _comicArchiveService;
        private readonly IDiskProvider _diskProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public WorkFileIntegrityService(ISeriesService seriesService,
                                        IMediaFileRepository mediaFileRepository,
                                        IComicArchiveService comicArchiveService,
                                        IDiskProvider diskProvider,
                                        IEventAggregator eventAggregator,
                                        Logger logger)
        {
            _seriesService = seriesService;
            _mediaFileRepository = mediaFileRepository;
            _comicArchiveService = comicArchiveService;
            _diskProvider = diskProvider;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public List<string> GetDamagedFiles()
        {
            var damaged = _mediaFileRepository.GetDamagedFiles();

            if (damaged.Empty())
            {
                return new List<string>();
            }

            var seriesPaths = _seriesService.GetAllSeriesPaths();

            return damaged.OrderBy(f => f.Id)
                          .Select(f => seriesPaths.TryGetValue(f.SeriesId, out var seriesPath) ? Path.Combine(seriesPath, f.RelativePath) : f.RelativePath)
                          .ToList();
        }

        public void Execute(CheckWorkFileIntegrityCommand message)
        {
            var damagedCount = 0;

            foreach (var series in _seriesService.GetAllSeries())
            {
                _logger.ProgressInfo("Checking file integrity for {0}", series.Title);

                var changed = new List<WorkFile>();

                foreach (var workFile in _mediaFileRepository.GetFilesBySeries(series.Id))
                {
                    var path = Path.Combine(series.Path, workFile.RelativePath);
                    var isDamaged = IsDamaged(path);

                    if (isDamaged == null)
                    {
                        continue;
                    }

                    if (isDamaged.Value)
                    {
                        _logger.Warn("File is damaged or unreadable: {0}", path);
                        damagedCount++;
                    }

                    if (workFile.IsDamaged != isDamaged.Value)
                    {
                        workFile.IsDamaged = isDamaged.Value;
                        changed.Add(workFile);
                    }
                }

                if (changed.Any())
                {
                    _mediaFileRepository.SetFields(changed, f => f.IsDamaged);
                }
            }

            _logger.ProgressInfo("File integrity check complete, {0} damaged file(s) found", damagedCount);

            _eventAggregator.PublishEvent(new WorkFileIntegrityCheckedEvent());
        }

        private bool? IsDamaged(string path)
        {
            try
            {
                if (!_diskProvider.FileExists(path))
                {
                    return null;
                }

                return !_comicArchiveService.IsIntact(path);
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                _logger.Debug("File was removed before it could be checked: {0}", path);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.Warn(ex, "Unable to check file integrity, access denied: {0}", path);
            }

            return null;
        }
    }
}
