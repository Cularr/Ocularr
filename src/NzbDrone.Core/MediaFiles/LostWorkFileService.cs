using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.MediaFiles
{
    public class LostWorkFileService : IHandle<WorkInfoRefreshedEvent>
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly IWorkLinkRepository _workLinkRepository;
        private readonly ISharedWorkFileTransfer _transfer;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IDiskProvider _diskProvider;
        private readonly IMetadataFileService _metadataFileService;
        private readonly IOtherExtraFileService _otherExtraFileService;
        private readonly Logger _logger;

        public LostWorkFileService(IMediaFileService mediaFileService,
                                   IWorkFileWorkRepository workFileWorkRepository,
                                   IWorkLinkRepository workLinkRepository,
                                   ISharedWorkFileTransfer transfer,
                                   IRecycleBinProvider recycleBinProvider,
                                   IDiskProvider diskProvider,
                                   IMetadataFileService metadataFileService,
                                   IOtherExtraFileService otherExtraFileService,
                                   Logger logger)
        {
            _mediaFileService = mediaFileService;
            _workFileWorkRepository = workFileWorkRepository;
            _workLinkRepository = workLinkRepository;
            _transfer = transfer;
            _recycleBinProvider = recycleBinProvider;
            _diskProvider = diskProvider;
            _metadataFileService = metadataFileService;
            _otherExtraFileService = otherExtraFileService;
            _logger = logger;
        }

        private List<int> LinkedWorkIds(WorkFile workFile, HashSet<int> removedIds, out List<WorkFileWork> deleted)
        {
            var fileWorks = _workFileWorkRepository.GetByWorkFileId(workFile.Id);
            var lost = fileWorks.Where(w => removedIds.Contains(w.WorkId)).ToList();

            deleted = new List<WorkFileWork>();

            if (lost.Count < fileWorks.Count)
            {
                _workFileWorkRepository.DeleteMany(lost);
                return null;
            }

            var linkedIds = _workLinkRepository.GetByWorkIds(fileWorks.Select(w => w.WorkId).ToList()).Select(l => l.WorkId).ToHashSet();

            deleted = fileWorks.Where(w => !linkedIds.Contains(w.WorkId)).ToList();

            return fileWorks.Select(w => w.WorkId).Where(linkedIds.Contains).ToList();
        }

        private void Delete(Series series, WorkFile workFile)
        {
            var path = Path.Combine(series.Path, workFile.RelativePath);

            if (_diskProvider.MediaExists(path))
            {
                var subfolder = _diskProvider.GetParentFolder(series.Path).GetRelativePath(_diskProvider.GetParentFolder(path));
                _recycleBinProvider.DeleteMedia(path, subfolder);
            }

            DeleteExtraFiles(_metadataFileService, series, workFile);
            DeleteExtraFiles(_otherExtraFileService, series, workFile);
            _mediaFileService.Delete(workFile, DeleteMediaFileReason.NoLinkedChapters);
            _logger.Info("Deleted {0} from {1}, another series holds its own file", workFile, series);
        }

        private void DeleteExtraFiles<TExtraFile>(IExtraFileService<TExtraFile> extraFileService, Series series, WorkFile workFile)
            where TExtraFile : ExtraFile, new()
        {
            foreach (var extraFile in extraFileService.GetFilesByWorkFile(workFile.Id).Where(f => f.SeriesId == series.Id))
            {
                var path = Path.Combine(series.Path, extraFile.RelativePath);

                try
                {
                    if (_diskProvider.FileExists(path))
                    {
                        _recycleBinProvider.DeleteFile(path, _diskProvider.GetParentFolder(series.Path).GetRelativePath(_diskProvider.GetParentFolder(path)));
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to remove extra file {0}", path);
                }
            }
        }

        public void Handle(WorkInfoRefreshedEvent message)
        {
            if (message.Removed.Empty())
            {
                return;
            }

            var series = message.Series;
            var removedIds = message.Removed.Select(w => w.Id).ToHashSet();
            var files = _mediaFileService.GetFilesByWorks(removedIds.ToList())
                                         .Where(f => f.SeriesId == series.Id);
            var moved = new List<WorkFileTransfer>();

            var planned = new List<LostFilePlan>();

            foreach (var workFile in files)
            {
                try
                {
                    var workIds = LinkedWorkIds(workFile, removedIds, out var deleted);

                    if (workIds == null || workIds.Empty())
                    {
                        continue;
                    }

                    var holders = _transfer.FindHolders(series, workIds);

                    if (holders.Any())
                    {
                        planned.Add(new LostFilePlan(workFile, workIds, deleted, holders.First(), _transfer.HoldsFile(holders.CheckedHolders(), workIds, workFile)));
                    }
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Unable to move {0} of {1}", workFile, series);
                }
            }

            foreach (var (workFile, workIds, deleted, holder, held) in planned)
            {
                try
                {
                    if (held)
                    {
                        Delete(series, workFile);
                        continue;
                    }

                    var renamed = _transfer.Move(series, holder, workFile, workIds, deleted);

                    if (renamed != null)
                    {
                        moved.Add(new WorkFileTransfer(holder, renamed));
                    }
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Unable to move {0} of {1}", workFile, series);
                }
            }

            _transfer.Finish(series, moved);
        }

        private sealed record LostFilePlan(WorkFile File, List<int> WorkIds, List<WorkFileWork> Deleted, Series Holder, bool Held);
    }
}
