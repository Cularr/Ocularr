using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.MediaCover
{
    public interface IMapWorkCoversToLocal
    {
        List<MediaCover> ConvertToLocalUrls(Work work, SeriesWorks seriesWorks);
    }

    public class WorkCoverService : IHandleAsync<WorkInfoRefreshedEvent>, IMapWorkCoversToLocal
    {
        private const int CoverHeight = 500;
        private const int WorkLockCount = 32;

        private readonly ICoverDownloader _coverDownloader;
        private readonly IWorkService _workService;
        private readonly IDiskProvider _diskProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly Logger _logger;
        private readonly string _coverRootFolder;
        private readonly SemaphoreSlim[] _workLocks = new SemaphoreSlim[WorkLockCount];

        public WorkCoverService(ICoverDownloader coverDownloader,
                                IWorkService workService,
                                IDiskProvider diskProvider,
                                IEventAggregator eventAggregator,
                                IAppFolderInfo appFolderInfo,
                                IConfigFileProvider configFileProvider,
                                Logger logger)
        {
            _coverDownloader = coverDownloader;
            _workService = workService;
            _diskProvider = diskProvider;
            _eventAggregator = eventAggregator;
            _configFileProvider = configFileProvider;
            _logger = logger;
            _coverRootFolder = appFolderInfo.GetMediaCoverPath();
        }

        public List<MediaCover> ConvertToLocalUrls(Work work, SeriesWorks seriesWorks)
        {
            var cover = GetLocalCover(work) ?? GetSisters(work, seriesWorks).Select(GetLocalCover).FirstOrDefault(c => c != null);

            return cover == null ? new List<MediaCover>() : new List<MediaCover> { cover };
        }

        public void HandleAsync(WorkInfoRefreshedEvent message)
        {
            var updated = new List<Work>();

            foreach (var work in _workService.GetWorksBySeries(message.Series.Id))
            {
                var workLock = GetWorkLock(work.Id);

                workLock.Wait();

                try
                {
                    if (EnsureCover(work))
                    {
                        updated.Add(work);
                    }
                }
                finally
                {
                    workLock.Release();
                }
            }

            if (updated.Any())
            {
                _eventAggregator.PublishEvent(new WorkCoversUpdatedEvent(message.Series, updated));
            }
        }

        private SemaphoreSlim GetWorkLock(int workId)
        {
            var index = (int)((uint)workId % WorkLockCount);
            var workLock = Volatile.Read(ref _workLocks[index]);

            if (workLock != null)
            {
                return workLock;
            }

            var created = new SemaphoreSlim(1, 1);

            return Interlocked.CompareExchange(ref _workLocks[index], created, null) ?? created;
        }

        private bool EnsureCover(Work work)
        {
            var cover = GetCover(work);

            if (cover == null)
            {
                return DeleteCovers(work, null);
            }

            var coverPath = GetCoverPath(work, cover);

            if (_diskProvider.FileExists(coverPath))
            {
                DeleteCovers(work, coverPath);
                return false;
            }

            var downloadPath = coverPath + ".download";

            try
            {
                if (!_coverDownloader.Download(cover, downloadPath, work))
                {
                    return false;
                }

                try
                {
                    _coverDownloader.Resize(downloadPath, coverPath, CoverHeight);
                }
                catch (Exception e)
                {
                    _logger.Debug(e, "Couldn't resize cover for {0}, using full size image instead.", work);
                    _diskProvider.MoveFile(downloadPath, coverPath, true);
                }

                DeleteCovers(work, coverPath);

                return true;
            }
            catch (HttpException e)
            {
                _logger.Warn("Couldn't download cover for {0}. {1}", work, e.Message);
            }
            catch (WebException e)
            {
                _logger.Warn("Couldn't download cover for {0}. {1}", work, e.Message);
            }
            catch (Exception e)
            {
                _logger.Error(e, "Couldn't download cover for {0}", work);
            }
            finally
            {
                if (_diskProvider.FileExists(downloadPath))
                {
                    _diskProvider.DeleteFile(downloadPath);
                }
            }

            return false;
        }

        private bool DeleteCovers(Work work, string keepPath)
        {
            var folder = GetWorkFolder(work.Id);

            if (!_diskProvider.FolderExists(folder))
            {
                return false;
            }

            var files = _diskProvider.GetFiles(folder, false)
                                     .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) && (keepPath == null || !f.PathEquals(keepPath)))
                                     .ToList();

            foreach (var file in files)
            {
                _diskProvider.DeleteFile(file);
            }

            return files.Any();
        }

        private MediaCover GetLocalCover(Work work)
        {
            var cover = GetCover(work);

            if (cover == null || !_diskProvider.FileExists(GetCoverPath(work, cover)))
            {
                return null;
            }

            return new MediaCover(MediaCoverTypes.Poster, cover.RemoteUrl)
            {
                Url = _configFileProvider.UrlBase + "/MediaCover/works/" + work.Id + "/" + GetFileName(cover)
            };
        }

        private static IEnumerable<Work> GetSisters(Work work, SeriesWorks seriesWorks)
        {
            if (work.Kind != WorkKind.Volume || !work.EffectiveNumber.HasValue)
            {
                return Enumerable.Empty<Work>();
            }

            var editions = seriesWorks.GetCollections(work);

            return seriesWorks.Works.Where(w => w.Id != work.Id && w.Kind == WorkKind.Volume && w.EffectiveNumber == work.EffectiveNumber)
                              .Where(w => seriesWorks.GetCollections(w).Any(c => editions.Any(e => IsSisterEdition(e, c))))
                              .OrderBy(w => w.Id);
        }

        private static bool IsSisterEdition(WorkCollection edition, WorkCollection other)
        {
            return other.Id != edition.Id &&
                   other.Medium != edition.Medium &&
                   string.Equals(other.EditionName, edition.EditionName, StringComparison.OrdinalIgnoreCase) &&
                   other.GetLanguage() == edition.GetLanguage();
        }

        private static MediaCover GetCover(Work work)
        {
            return work.Images?.FirstOrDefault(i => i.CoverType == MediaCoverTypes.Poster && i.RemoteUrl.IsNotNullOrWhiteSpace());
        }

        private string GetWorkFolder(int workId)
        {
            return Path.Combine(_coverRootFolder, "works", workId.ToString());
        }

        private string GetCoverPath(Work work, MediaCover cover)
        {
            return Path.Combine(GetWorkFolder(work.Id), GetFileName(cover));
        }

        private static string GetFileName(MediaCover cover)
        {
            return cover.RemoteUrl.SHA256Hash()[..20] + ".jpg";
        }
    }
}
