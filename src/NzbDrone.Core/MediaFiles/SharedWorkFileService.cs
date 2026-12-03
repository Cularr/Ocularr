using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Extras;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.MediaFiles
{
    public class SharedWorkFileService : IHandle<ChapterImportedEvent>,
                                         IHandle<WorkInfoRefreshedEvent>,
                                         IHandle<SeriesScannedEvent>,
                                         IHandle<SeriesAddCompletedEvent>
    {
        private readonly IConfigService _configService;
        private readonly IWorkLinkRepository _workLinkRepository;
        private readonly ISeriesService _seriesService;
        private readonly IWorkService _workService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IExtraService _extraService;
        private readonly IDiskProvider _diskProvider;
        private readonly ILinkedWorkFileService _linkedWorkFileService;
        private readonly Logger _logger;

        public SharedWorkFileService(IConfigService configService,
                                     IWorkLinkRepository workLinkRepository,
                                     ISeriesService seriesService,
                                     IWorkService workService,
                                     IMediaFileService mediaFileService,
                                     IMoveWorkFiles workFileMover,
                                     IExtraService extraService,
                                     IDiskProvider diskProvider,
                                     ILinkedWorkFileService linkedWorkFileService,
                                     Logger logger)
        {
            _configService = configService;
            _workLinkRepository = workLinkRepository;
            _seriesService = seriesService;
            _workService = workService;
            _mediaFileService = mediaFileService;
            _workFileMover = workFileMover;
            _extraService = extraService;
            _diskProvider = diskProvider;
            _linkedWorkFileService = linkedWorkFileService;
            _logger = logger;
        }

        public void Handle(ChapterImportedEvent message)
        {
            var mode = _configService.SharedWorkFiles;

            if (mode == SharedWorkFileMode.None)
            {
                return;
            }

            var source = message.ImportedChapter;
            var sourcePath = Path.Combine(message.ChapterInfo.Series.Path, source.RelativePath);
            var workIds = (source.Works?.Value ?? message.ChapterInfo.Works).Select(w => w.Id).Distinct().ToList();

            foreach (var copy in message.ChapterInfo.ReplacedCopies)
            {
                _linkedWorkFileService.Relink(source, sourcePath, copy, Path.GetExtension(sourcePath));
            }

            if (workIds.Empty())
            {
                return;
            }

            var links = _workLinkRepository.GetByWorkIds(workIds);
            var targetIds = links.Where(l => l.SeriesId != source.SeriesId)
                                 .SeriesLinkedToAll(workIds)
                                 .Where(id => links.Where(l => l.SeriesId == id).All(l => l.Monitored))
                                 .ToList();

            if (targetIds.Empty())
            {
                return;
            }

            foreach (var target in _seriesService.GetSeries(targetIds).Where(s => s.Monitored))
            {
                if (!Holds(target, source, workIds))
                {
                    Link(source, sourcePath, target, workIds, mode);
                }
            }
        }

        public void Handle(WorkInfoRefreshedEvent message)
        {
            if (message.Added.Any() && message.Series.AddOptions == null)
            {
                LinkExisting(message.Series, message.Added.Select(w => w.Id).ToHashSet());
            }
        }

        public void Handle(SeriesScannedEvent message)
        {
            if (message.Series.AddOptions == null)
            {
                LinkExisting(message.Series, null);
            }
        }

        public void Handle(SeriesAddCompletedEvent message)
        {
            LinkExisting(message.Series, null);
        }

        private void LinkExisting(Series target, ICollection<int> onlyWorkIds)
        {
            var mode = _configService.SharedWorkFiles;

            if (mode == SharedWorkFileMode.None || !target.Monitored)
            {
                return;
            }

            var seriesWorks = _workService.GetSeriesWorks(target.Id);
            var deletedIds = _workService.GetWorksMissingFromDisk(target.Id).ToHashSet();
            var monitoredIds = seriesWorks.Works.Where(w => w.Monitored && !deletedIds.Contains(w.Id)).Select(w => w.Id).ToHashSet();
            var candidateIds = monitoredIds.Where(id => onlyWorkIds == null || onlyWorkIds.Contains(id)).ToList();

            if (candidateIds.Empty())
            {
                return;
            }

            var files = _mediaFileService.GetFilesByWorks(candidateIds)
                                         .Where(f => f.SeriesId != target.Id)
                                         .DistinctBy(f => f.Id)
                                         .Where(f => f.WorkIds().Any() && f.WorkIds().All(monitoredIds.Contains))
                                         .ToList();

            if (files.Empty())
            {
                return;
            }

            var seriesById = _seriesService.GetSeries(files.Select(f => f.SeriesId).Distinct()).ToDictionary(s => s.Id);
            var ownerOrder = seriesById.Values.OrderByOwner().Select(s => s.Id).ToList();
            var offered = files.Where(f => seriesById.ContainsKey(f.SeriesId))
                               .GroupBy(f => new { WorkIds = string.Join(",", f.WorkIds().OrderBy(id => id)), f.IsSplitPart, f.SplitPart })
                               .Select(g => g.OrderBy(f => ownerOrder.IndexOf(f.SeriesId)).First())
                               .ToList();

            foreach (var file in offered)
            {
                var workIds = file.WorkIds();

                if (!Holds(target, file, workIds, seriesWorks))
                {
                    Link(file, Path.Combine(seriesById[file.SeriesId].Path, file.RelativePath), target, workIds, mode);
                }
            }
        }

        private bool Holds(Series target, WorkFile source, List<int> workIds, SeriesWorks seriesWorks = null)
        {
            seriesWorks ??= _workService.GetSeriesWorks(target.Id);
            var works = seriesWorks.Works.Where(w => workIds.Contains(w.Id)).ToList();
            var relatedIds = works.SelectMany(seriesWorks.GetAncestors)
                                  .Select(w => w.Id)
                                  .Concat(source.IsSplitPart ? seriesWorks.GetCoveredIds(works) : Enumerable.Empty<int>())
                                  .Except(workIds)
                                  .ToList();

            if (relatedIds.Any() && _mediaFileService.GetFilesByWorks(relatedIds).Any(f => f.SeriesId == target.Id))
            {
                return true;
            }

            var files = _mediaFileService.GetFilesByWorks(workIds).Where(f => f.SeriesId == target.Id).ToList();
            var parts = files.Where(f => f.IsSplitPart).ToList();

            if (files.Any(f => !f.IsSplitPart) || (files.Any() && !source.IsSplitPart))
            {
                return true;
            }

            if (parts.Empty())
            {
                return false;
            }

            var combined = parts.Append(source).ToList();
            var totals = combined.Where(f => f.SplitTotal.HasValue).Select(f => f.SplitTotal.Value).Distinct().ToList();

            return parts.Any(f => f.SplitPart == source.SplitPart) ||
                   totals.Count > 1 ||
                   (totals.Count == 1 && combined.Any(f => f.SplitPart > totals[0])) ||
                   SplitChapterValidator.IsCompleteSplit(parts.Select(f => f.SplitPart), combined.Select(f => f.SplitTotal)) ||
                   !SplitChapterValidator.AreFromSameSource(combined.Select(f => f.ReleaseGroup));
        }

        private string MountRoot(string path)
        {
            while (path != null && !_diskProvider.FolderExists(path))
            {
                path = Path.GetDirectoryName(path);
            }

            return path == null ? null : _diskProvider.GetMount(path)?.RootDirectory;
        }

        private void RemoveEmptySubfolders(Series target)
        {
            try
            {
                if (_diskProvider.FolderExists(target.Path))
                {
                    _diskProvider.RemoveEmptySubfolders(target.Path);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to remove empty folders in {0}", target);
            }
        }

        private void Link(WorkFile source, string sourcePath, Series target, List<int> workIds, SharedWorkFileMode mode)
        {
            if (mode == SharedWorkFileMode.HardLink)
            {
                var sourceRoot = MountRoot(_diskProvider.FolderExists(sourcePath) ? sourcePath : Path.GetDirectoryName(sourcePath));
                var targetRoot = MountRoot(target.Path);

                if (sourceRoot != null && targetRoot != null && sourceRoot != targetRoot)
                {
                    _logger.Debug("Unable to hardlink '{0}' into {1}, they are on different mounts", sourcePath, target);
                    return;
                }
            }

            var works = _workService.GetWorks(target.Id, workIds);
            var workFile = new WorkFile
            {
                SeriesId = target.Id,
                Path = sourcePath,
                RelativePath = source.RelativePath,
                VolumeNumber = works.Select(w => w.VolumeNumber).FirstOrDefault(),
                Size = source.Size,
                DateAdded = DateTime.UtcNow,
                OriginalFilePath = source.OriginalFilePath,
                SceneName = source.SceneName,
                ReleaseGroup = source.ReleaseGroup,
                ReleaseHash = source.ReleaseHash,
                Quality = source.Quality,
                Languages = source.Languages,
                LanguageDetected = source.LanguageDetected,
                MediaInfo = source.MediaInfo,
                IndexerFlags = source.IndexerFlags,
                ReleaseType = source.ReleaseType,
                IsSplitPart = source.IsSplitPart,
                SplitPart = source.SplitPart,
                SplitTotal = source.SplitTotal,
                IsDamaged = source.IsDamaged,
                Works = works
            };

            try
            {
                _workFileMover.LinkWorkFile(workFile, target, works, mode == SharedWorkFileMode.HardLink ? TransferMode.HardLink : TransferMode.HardLinkOrCopy);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to link '{0}' into {1}", sourcePath, target);
                RemoveEmptySubfolders(target);

                return;
            }

            _mediaFileService.Add(workFile);

            try
            {
                _extraService.CreateAfterChapterImport(target, workFile);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to create extra files for '{0}' in {1}", workFile.RelativePath, target);
            }

            _logger.Info("Linked '{0}' into {1}", sourcePath, target);
        }
    }
}
