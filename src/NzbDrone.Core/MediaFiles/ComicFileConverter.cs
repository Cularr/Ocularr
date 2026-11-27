using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicFileConverter
    {
        void ConvertImported(WorkFile workFile, Series series);
        string ConvertToCbz(string path);
    }

    public class ComicFileConverter : IComicFileConverter, IExecute<ConvertSeriesFilesCommand>
    {
        private const string CbzExtension = ".cbz";
        private const long MaxConvertedBytes = 4L * 1024 * 1024 * 1024;
        private const long MinFreeSpaceBytes = 100L * 1024 * 1024;

        private readonly IComicCbzPageWriter _comicCbzPageWriter;
        private readonly IUpdateComicInfo _updateComicInfo;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly ISeriesService _seriesService;
        private readonly IComicTagService _comicTagService;
        private readonly ILinkedWorkFileService _linkedWorkFileService;
        private readonly IConfigService _configService;
        private readonly IDiskProvider _diskProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ComicFileConverter(IComicCbzPageWriter comicCbzPageWriter,
                                  IUpdateComicInfo updateComicInfo,
                                  IMediaFileAttributeService mediaFileAttributeService,
                                  IRecycleBinProvider recycleBinProvider,
                                  IMediaFileService mediaFileService,
                                  ISeriesService seriesService,
                                  IComicTagService comicTagService,
                                  ILinkedWorkFileService linkedWorkFileService,
                                  IConfigService configService,
                                  IDiskProvider diskProvider,
                                  IEventAggregator eventAggregator,
                                  Logger logger)
        {
            _comicCbzPageWriter = comicCbzPageWriter;
            _updateComicInfo = updateComicInfo;
            _mediaFileAttributeService = mediaFileAttributeService;
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _seriesService = seriesService;
            _comicTagService = comicTagService;
            _linkedWorkFileService = linkedWorkFileService;
            _configService = configService;
            _diskProvider = diskProvider;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void ConvertImported(WorkFile workFile, Series series)
        {
            if (!_configService.ConvertToCbz)
            {
                return;
            }

            try
            {
                Convert(workFile, series);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to convert {0} to CBZ", workFile.RelativePath);
            }
        }

        public string ConvertToCbz(string path)
        {
            path = Path.TrimEndingDirectorySeparator(path);

            var isFolder = _diskProvider.FolderExists(path);
            var destination = isFolder && !Path.GetExtension(path).Equals(ComicFolder.Extension, StringComparison.OrdinalIgnoreCase)
                ? path + CbzExtension
                : Path.ChangeExtension(path, CbzExtension);
            var partial = ComicArchiveEntries.GetPartialPath(destination);

            try
            {
                if (!_comicCbzPageWriter.CanWritePages(path))
                {
                    return null;
                }

                if (_diskProvider.MediaExists(destination))
                {
                    _logger.Warn("Unable to convert {0}, {1} already exists", path, destination);
                    return null;
                }

                var maxBytes = GetMaxBytes(Path.GetDirectoryName(destination));

                if (maxBytes <= 0)
                {
                    _logger.Warn("Unable to convert {0}, not enough free space", path);
                    return null;
                }

                int pages;

                using (var stream = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    pages = _comicCbzPageWriter.WritePages(path, zip, maxBytes);
                }

                if (pages == 0 || CountPages(partial) != pages)
                {
                    _logger.Debug("Not converting {0}, its pages can't be copied without changing them", path);
                    _diskProvider.DeleteFile(partial);
                    return null;
                }

                _diskProvider.FileSetLastWriteTime(partial, isFolder ? _diskProvider.FolderGetLastWrite(path) : _diskProvider.FileGetLastWrite(path));
                _mediaFileAttributeService.SetFilePermissions(partial);
                _diskProvider.MoveFile(partial, destination);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to convert {0} to CBZ", path);

                if (_diskProvider.FileExists(partial))
                {
                    _diskProvider.DeleteFile(partial);
                }

                return null;
            }

            _logger.Info("Converted {0} to {1}", path, destination);

            return destination;
        }

        public void Execute(ConvertSeriesFilesCommand message)
        {
            foreach (var seriesId in message.SeriesIds)
            {
                var series = _seriesService.GetSeries(seriesId);
                var converted = new List<RenamedWorkFile>();
                var relinked = new List<RelinkedFile>();

                _logger.ProgressInfo("Converting files in series: {0}", series.Title);

                foreach (var workFile in _mediaFileService.GetFilesBySeries(seriesId))
                {
                    var previousRelativePath = workFile.RelativePath;
                    var previousPath = Path.Combine(series.Path, previousRelativePath);
                    List<WorkFile> copies;

                    try
                    {
                        copies = _linkedWorkFileService.FindCopies(workFile);

                        if (!Convert(workFile, series))
                        {
                            continue;
                        }

                        _mediaFileService.Update(workFile);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Unable to convert {0} to CBZ", previousPath);
                        continue;
                    }

                    try
                    {
                        _comicTagService.WriteTags(workFile, false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to write tags for {0}", workFile.RelativePath);
                    }

                    foreach (var copy in copies)
                    {
                        try
                        {
                            var copySeries = _seriesService.GetSeries(copy.SeriesId);
                            var renamed = new RenamedWorkFile
                            {
                                WorkFile = copy,
                                PreviousRelativePath = copy.RelativePath,
                                PreviousPath = Path.Combine(copySeries.Path, copy.RelativePath)
                            };

                            if (_linkedWorkFileService.Relink(workFile, Path.Combine(series.Path, workFile.RelativePath), copy, CbzExtension) &&
                                copy.RelativePath != renamed.PreviousRelativePath)
                            {
                                relinked.Add(new RelinkedFile(copySeries, renamed));
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.Warn(ex, "Unable to relink {0} to {1}", copy, workFile.RelativePath);
                        }
                    }

                    converted.Add(new RenamedWorkFile
                    {
                        WorkFile = workFile,
                        PreviousRelativePath = previousRelativePath,
                        PreviousPath = previousPath
                    });

                    _eventAggregator.PublishEvent(new WorkFileRenamedEvent(series, workFile, previousPath));
                }

                if (converted.Any())
                {
                    _eventAggregator.PublishEvent(new SeriesRenamedEvent(series, converted));
                }

                foreach (var group in relinked.GroupBy(r => r.Series.Id))
                {
                    _eventAggregator.PublishEvent(new SeriesRenamedEvent(group.First().Series, group.Select(r => r.Renamed).ToList()));
                }

                _logger.ProgressInfo("Converted {0} files in series: {1}", converted.Count, series.Title);
            }
        }

        private bool Convert(WorkFile workFile, Series series)
        {
            var path = Path.Combine(series.Path, workFile.RelativePath);
            var destination = ConvertToCbz(path);

            if (destination == null)
            {
                return false;
            }

            var originalFiles = CountOriginalFiles(path);

            try
            {
                var rootFolder = _diskProvider.GetParentFolder(series.Path);
                _recycleBinProvider.DeleteMedia(path, rootFolder.GetRelativePath(_diskProvider.GetParentFolder(path)));
            }
            catch (Exception ex)
            {
                if (CountOriginalFiles(path) == originalFiles)
                {
                    _diskProvider.DeleteFile(destination);
                    throw;
                }

                _logger.Warn(ex, "Original of {0} was only partly removed", destination);
            }

            workFile.RelativePath = series.Path.GetRelativePath(destination);
            workFile.Path = destination;

            try
            {
                workFile.Size = _diskProvider.GetFileSize(destination);

                if (!_updateComicInfo.Update(workFile, series))
                {
                    workFile.MediaInfo = null;
                }
            }
            catch (Exception ex)
            {
                workFile.MediaInfo = null;
                _logger.Warn(ex, "Unable to read converted file {0}", destination);
            }

            return true;
        }

        private int CountOriginalFiles(string path)
        {
            if (_diskProvider.FolderExists(path))
            {
                return _diskProvider.GetContentFiles(path).Count;
            }

            return _diskProvider.FileExists(path) ? 1 : 0;
        }

        private long GetMaxBytes(string folder)
        {
            var free = _diskProvider.GetAvailableSpace(folder);
            var reserve = Math.Max(MinFreeSpaceBytes, _configService.MinimumFreeSpaceWhenImporting * 1024L * 1024L);

            return free.HasValue ? Math.Min(MaxConvertedBytes, free.Value - reserve) : MaxConvertedBytes;
        }

        private int CountPages(string path)
        {
            using var zip = new ZipArchive(_diskProvider.OpenReadStream(path), ZipArchiveMode.Read);

            return zip.Entries.Count(e => ComicArchiveEntries.IsImageEntry(e.FullName));
        }

        private sealed record RelinkedFile(Series Series, RenamedWorkFile Renamed);
    }
}
