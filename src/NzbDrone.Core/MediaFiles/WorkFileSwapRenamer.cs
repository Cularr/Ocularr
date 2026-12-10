using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IWorkFileSwapRenamer
    {
        List<RenamedWorkFile> RenameSwapped(List<WorkFile> workFiles, Series series);
    }

    public class WorkFileSwapRenamer : IWorkFileSwapRenamer
    {
        private readonly IWorkService _workService;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IComicContainerInspector _comicContainerInspector;
        private readonly IMoveWorkFiles _workFileMover;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IParkExtraFiles _extraFileParker;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public WorkFileSwapRenamer(IWorkService workService,
                                   IBuildFileNames filenameBuilder,
                                   IComicContainerInspector comicContainerInspector,
                                   IMoveWorkFiles workFileMover,
                                   IDiskTransferService diskTransferService,
                                   IDiskProvider diskProvider,
                                   IMediaFileService mediaFileService,
                                   IParkExtraFiles extraFileParker,
                                   IEventAggregator eventAggregator,
                                   Logger logger)
        {
            _workService = workService;
            _filenameBuilder = filenameBuilder;
            _comicContainerInspector = comicContainerInspector;
            _workFileMover = workFileMover;
            _diskTransferService = diskTransferService;
            _diskProvider = diskProvider;
            _mediaFileService = mediaFileService;
            _extraFileParker = extraFileParker;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public List<RenamedWorkFile> RenameSwapped(List<WorkFile> workFiles, Series series)
        {
            var works = _workService.GetWorksBySeries(series.Id);
            var newPaths = workFiles.ToDictionary(f => f, f => GetNewPath(f, series, works));
            var handled = new HashSet<WorkFile>();
            var renamed = new List<RenamedWorkFile>();

            foreach (var first in workFiles.Where(f => newPaths[f] != null))
            {
                var chain = GetChain(first, workFiles, newPaths, handled, series);

                if (chain == null)
                {
                    continue;
                }

                handled.UnionWith(chain);
                renamed.AddRange(Rotate(chain, GetStem(newPaths[chain.Last()]).PathEquals(GetStem(GetPath(first, series))), series));
            }

            return renamed;
        }

        private List<WorkFile> GetChain(WorkFile first, List<WorkFile> workFiles, Dictionary<WorkFile, string> newPaths, HashSet<WorkFile> handled, Series series)
        {
            var chain = new List<WorkFile> { first };

            while (!handled.Contains(chain.Last()))
            {
                var current = chain.Last();
                var candidates = workFiles.Where(f => f != current && newPaths[f] != null).ToList();
                var next = candidates.FirstOrDefault(f => newPaths[current].PathEquals(GetPath(f, series))) ??
                           candidates.FirstOrDefault(f => GetStem(newPaths[current]).PathEquals(GetStem(GetPath(f, series))));

                if (next == null || next == first)
                {
                    return chain.Count > 1 ? chain : null;
                }

                if (handled.Contains(next) || chain.Contains(next))
                {
                    return null;
                }

                chain.Add(next);
            }

            return null;
        }

        private string GetNewPath(WorkFile workFile, Series series, List<Work> works)
        {
            var workIds = workFile.Works.Value.Select(w => w.Id).ToHashSet();
            var worksInFile = works.Where(w => workIds.Contains(w.Id)).ToList();

            try
            {
                return worksInFile.Any() ? _filenameBuilder.BuildFilePath(worksInFile, series, workFile, _comicContainerInspector.GetExtension(GetPath(workFile, series))) : null;
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to build new path for {0}", workFile);
                return null;
            }
        }

        private List<RenamedWorkFile> Rotate(List<WorkFile> chain, bool isCycle, Series series)
        {
            var first = chain[0];
            var relativePaths = chain.Select(f => f.RelativePath).ToList();
            var paths = chain.Select(f => GetPath(f, series)).ToList();
            var asideFolder = Path.Combine(Path.GetDirectoryName(paths[0]), ".swap");
            var asidePath = Path.Combine(asideFolder, Path.GetFileName(paths[0]));
            var moved = new List<int>();

            try
            {
                if (isCycle)
                {
                    _diskProvider.CreateFolder(asideFolder);
                    Transfer(paths[0], asidePath);
                    first.RelativePath = series.Path.GetRelativePath(asidePath);
                }

                for (var i = chain.Count - 1; i > 0; i--)
                {
                    _workFileMover.MoveWorkFile(chain[i], series);
                    moved.Add(i);
                }

                _workFileMover.MoveWorkFile(first, series);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to rename swapped files {0}", string.Join(", ", paths));

                foreach (var i in Enumerable.Reverse(moved))
                {
                    Restore(GetPath(chain[i], series), paths[i]);
                }

                if (isCycle && first.RelativePath != relativePaths[0])
                {
                    Restore(asidePath, paths[0]);
                }

                for (var i = 0; i < chain.Count; i++)
                {
                    chain[i].RelativePath = relativePaths[i];
                }

                DeleteAsideFolder(asideFolder, isCycle);

                return new List<RenamedWorkFile>();
            }

            DeleteAsideFolder(asideFolder, isCycle);
            _extraFileParker.Park(series, chain);

            return chain.Select((f, i) => Renamed(f, relativePaths[i], paths[i], series)).ToList();
        }

        private void Restore(string sourcePath, string targetPath)
        {
            try
            {
                Transfer(sourcePath, targetPath);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to move {0} back to {1}", sourcePath, targetPath);
            }
        }

        private void DeleteAsideFolder(string asideFolder, bool isCycle)
        {
            try
            {
                if (isCycle && _diskProvider.FolderExists(asideFolder) && _diskProvider.FolderEmpty(asideFolder))
                {
                    _diskProvider.DeleteFolder(asideFolder, false);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to delete {0}", asideFolder);
            }
        }

        private RenamedWorkFile Renamed(WorkFile workFile, string previousRelativePath, string previousPath, Series series)
        {
            _mediaFileService.Update(workFile);
            _logger.Debug("Renamed chapter file: {0}", workFile);
            _eventAggregator.PublishEvent(new WorkFileRenamedEvent(series, workFile, previousPath));

            return new RenamedWorkFile
            {
                WorkFile = workFile,
                PreviousRelativePath = previousRelativePath,
                PreviousPath = previousPath
            };
        }

        private void Transfer(string sourcePath, string targetPath)
        {
            if (_diskProvider.FolderExists(sourcePath))
            {
                _diskTransferService.TransferFolder(sourcePath, targetPath, TransferMode.Move);
                return;
            }

            _diskTransferService.TransferFile(sourcePath, targetPath, TransferMode.Move);
        }

        private static string GetStem(string path)
        {
            return MediaFileExtensions.Extensions.Contains(Path.GetExtension(path)) ? Path.ChangeExtension(path, null) : path;
        }

        private static string GetPath(WorkFile workFile, Series series)
        {
            return Path.Combine(series.Path, workFile.RelativePath);
        }
    }
}
