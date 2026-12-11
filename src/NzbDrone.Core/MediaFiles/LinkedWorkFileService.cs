using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface ILinkedWorkFileService
    {
        bool IsCopy(WorkFile a, WorkFile b);
        List<WorkFile> FindCopies(WorkFile source);
        bool Relink(WorkFile source, string sourcePath, WorkFile copy, string newExtension = null);
    }

    public class LinkedWorkFileService : ILinkedWorkFileService
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly ISeriesService _seriesService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IConfigService _configService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public LinkedWorkFileService(IMediaFileService mediaFileService,
                                     ISeriesService seriesService,
                                     IDiskProvider diskProvider,
                                     IDiskTransferService diskTransferService,
                                     IConfigService configService,
                                     IEventAggregator eventAggregator,
                                     Logger logger)
        {
            _mediaFileService = mediaFileService;
            _seriesService = seriesService;
            _diskProvider = diskProvider;
            _diskTransferService = diskTransferService;
            _configService = configService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public bool IsCopy(WorkFile a, WorkFile b)
        {
            return a.SeriesId != b.SeriesId &&
                   a.WorkIds().ToHashSet().SetEquals(b.WorkIds()) &&
                   a.IsChapterPart == b.IsChapterPart &&
                   a.ChapterPart == b.ChapterPart &&
                   a.Size == b.Size &&
                   Equals(a.Quality, b.Quality) &&
                   a.ReleaseGroup == b.ReleaseGroup &&
                   a.SceneName == b.SceneName &&
                   a.OriginalFilePath == b.OriginalFilePath &&
                   a.ReleaseHash == b.ReleaseHash;
        }

        public List<WorkFile> FindCopies(WorkFile source)
        {
            var workIds = source.WorkIds();

            if (source.Id == 0 || workIds.Empty())
            {
                return new List<WorkFile>();
            }

            return _mediaFileService.GetFilesByWorks(workIds)
                                    .Where(f => f.Id != source.Id && IsCopy(source, f))
                                    .DistinctBy(f => f.Id)
                                    .ToList();
        }

        public bool Relink(WorkFile source, string sourcePath, WorkFile copy, string newExtension = null)
        {
            var mode = _configService.SharedWorkFiles;

            if (mode == SharedWorkFileMode.None || _diskProvider.FolderExists(sourcePath))
            {
                return false;
            }

            Series copySeries;

            try
            {
                copySeries = _seriesService.GetSeries(copy.SeriesId);
            }
            catch (ModelNotFoundException)
            {
                _logger.Debug("Unable to relink {0}, its series no longer exists", copy);
                return false;
            }

            var oldPath = Path.Combine(copySeries.Path, copy.RelativePath);
            var newPath = newExtension == null ? oldPath : Path.ChangeExtension(oldPath, newExtension);
            var previousRelativePath = copy.RelativePath;

            if (newPath != oldPath && _diskProvider.MediaExists(newPath))
            {
                _logger.Debug("Unable to relink {0}, '{1}' already exists", copy, newPath);
                return false;
            }

            if (_diskProvider.FolderExists(oldPath) && _diskProvider.GetExtraFiles(oldPath).Any())
            {
                _logger.Debug("Unable to relink {0}, its folder holds other files", copy);
                return false;
            }

            var partial = ComicArchiveEntries.GetPartialPath(newPath);
            var backup = newPath == oldPath && _diskProvider.FileExists(oldPath) ? ComicArchiveEntries.GetPartialPath(oldPath) : null;
            var backedUp = false;

            try
            {
                _diskTransferService.TransferFile(sourcePath, partial, mode == SharedWorkFileMode.HardLink ? TransferMode.HardLink : TransferMode.HardLinkOrCopy, true);

                if (backup != null)
                {
                    _diskProvider.MoveFile(oldPath, backup);
                    backedUp = true;
                }

                _diskProvider.MoveFile(partial, newPath);
            }
            catch (Exception ex)
            {
                if (backedUp)
                {
                    _diskProvider.MoveFile(backup, oldPath);
                }

                if (_diskProvider.FileExists(partial))
                {
                    _diskProvider.DeleteFile(partial);
                }

                if (mode == SharedWorkFileMode.HardLink)
                {
                    _logger.Debug(ex, "Unable to relink {0} to '{1}'", copy, sourcePath);
                }
                else
                {
                    _logger.Warn(ex, "Unable to relink {0} to '{1}'", copy, sourcePath);
                }

                return false;
            }

            if (backedUp)
            {
                DeleteMedia(backup);
            }

            if (newPath != oldPath)
            {
                try
                {
                    DeleteMedia(oldPath);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to remove '{0}' after relinking {1}, keeping it", oldPath, copy);
                    _diskProvider.DeleteFile(newPath);
                    return false;
                }

                copy.RelativePath = copySeries.Path.GetRelativePath(newPath);
            }

            copy.Size = source.Size;
            copy.MediaInfo = source.MediaInfo;
            copy.Quality = source.Quality;
            copy.Languages = source.Languages;
            copy.LanguageDetected = source.LanguageDetected;
            copy.ReleaseGroup = source.ReleaseGroup;
            copy.SceneName = source.SceneName;
            copy.OriginalFilePath = source.OriginalFilePath;
            copy.ReleaseHash = source.ReleaseHash;
            copy.IndexerFlags = source.IndexerFlags;
            copy.ReleaseType = source.ReleaseType;
            copy.IsDamaged = source.IsDamaged;
            _mediaFileService.Update(copy);

            if (newPath != oldPath)
            {
                _eventAggregator.PublishEvent(new WorkFileRenamedEvent(copySeries, copy, oldPath, previousRelativePath));
            }

            _logger.Debug("Relinked {0} to '{1}'", copy, sourcePath);

            return true;
        }

        private void DeleteMedia(string path)
        {
            if (_diskProvider.FolderExists(path))
            {
                _diskProvider.DeleteFolder(path, true);
            }
            else
            {
                _diskProvider.DeleteFile(path);
            }
        }
    }
}
