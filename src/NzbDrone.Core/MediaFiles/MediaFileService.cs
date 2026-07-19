using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileService
    {
        WorkFile Add(WorkFile workFile);
        void Update(WorkFile workFile);
        void Update(List<WorkFile> workFiles);
        void Delete(WorkFile workFile, DeleteMediaFileReason reason);
        List<WorkFile> GetFilesBySeries(int seriesId);
        List<WorkFile> GetFilesBySeriesIds(List<int> seriesIds);
        List<WorkFile> GetFilesByWork(int workId);
        List<WorkFile> GetFilesByWorks(List<int> workIds);
        ILookup<int, WorkFile> GetFilesGroupedByWork(List<int> workIds);
        List<WorkFile> GetFilesByVolume(int seriesId, int volumeNumber);
        List<WorkFile> GetFiles(IEnumerable<int> ids);
        List<WorkFile> GetFilesWithoutMediaInfo();
        List<string> FilterExistingFiles(List<string> files, Series series);
        WorkFile Get(int id);
        List<WorkFile> Get(IEnumerable<int> ids);
        List<WorkFile> GetFilesWithRelativePath(int seriesId, string relativePath);
    }

    public class MediaFileService : IMediaFileService, IHandleAsync<SeriesDeletedEvent>
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly IWorkFileWorkRepository _workFileWorkRepository;
        private readonly Logger _logger;

        public MediaFileService(IMediaFileRepository mediaFileRepository, IWorkFileWorkRepository workFileWorkRepository, IEventAggregator eventAggregator, Logger logger)
        {
            _mediaFileRepository = mediaFileRepository;
            _workFileWorkRepository = workFileWorkRepository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public WorkFile Add(WorkFile workFile)
        {
            var addedFile = _mediaFileRepository.Insert(workFile);
            var works = workFile.Works?.Value ?? new List<Work>();

            _workFileWorkRepository.InsertMany(works.Select(w => w.Id).Distinct().Select(id => new WorkFileWork { WorkFileId = addedFile.Id, WorkId = id }).ToList());

            foreach (var work in works)
            {
                _logger.Debug("Linking [{0}] > [{1}]", addedFile.RelativePath, work);
            }

            _eventAggregator.PublishEvent(new WorkFileAddedEvent(addedFile));
            return addedFile;
        }

        public void Update(WorkFile workFile)
        {
            _mediaFileRepository.Update(workFile);
        }

        public void Update(List<WorkFile> workFiles)
        {
            _mediaFileRepository.UpdateMany(workFiles);
        }

        public void Delete(WorkFile workFile, DeleteMediaFileReason reason)
        {
            workFile.Works.LazyLoad();
            workFile.Path = Path.Combine(workFile.Series.Value.Path, workFile.RelativePath);

            foreach (var work in workFile.Works.Value ?? new List<Work>())
            {
                _logger.Debug("Detaching work {0} from file.", work.Id);
            }

            _workFileWorkRepository.DeleteByWorkFileId(workFile.Id);
            _mediaFileRepository.Delete(workFile);
            _eventAggregator.PublishEvent(new WorkFileDeletedEvent(workFile, reason));
        }

        public List<WorkFile> GetFilesBySeries(int seriesId)
        {
            return _mediaFileRepository.GetFilesBySeries(seriesId);
        }

        public List<WorkFile> GetFilesBySeriesIds(List<int> seriesIds)
        {
            return _mediaFileRepository.GetFilesBySeriesIds(seriesIds);
        }

        public List<WorkFile> GetFilesByWork(int workId)
        {
            return _mediaFileRepository.GetFilesByWork(workId);
        }

        public List<WorkFile> GetFilesByWorks(List<int> workIds)
        {
            return _mediaFileRepository.GetFilesByWorks(workIds);
        }

        public List<WorkFile> GetFilesByVolume(int seriesId, int volumeNumber)
        {
            return _mediaFileRepository.GetFilesByVolume(seriesId, volumeNumber);
        }

        public ILookup<int, WorkFile> GetFilesGroupedByWork(List<int> workIds)
        {
            var files = workIds.Any() ? _mediaFileRepository.GetFilesWithWorkIds(workIds) : new List<WorkFileAssociation>();

            return files.OrderBy(f => f.File.Id).ToLookup(f => f.WorkId, f => f.File);
        }

        public List<WorkFile> GetFiles(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<WorkFile> GetFilesWithoutMediaInfo()
        {
            return _mediaFileRepository.GetFilesWithoutMediaInfo();
        }

        public List<string> FilterExistingFiles(List<string> files, Series series)
        {
            var seriesFiles = GetFilesBySeries(series.Id);

            return FilterExistingFiles(files, seriesFiles, series);
        }

        public WorkFile Get(int id)
        {
            return _mediaFileRepository.Get(id);
        }

        public List<WorkFile> Get(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<WorkFile> GetFilesWithRelativePath(int seriesId, string relativePath)
        {
            return _mediaFileRepository.GetFilesWithRelativePath(seriesId, relativePath);
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            _workFileWorkRepository.DeleteByWorkFileIds(_mediaFileRepository.GetFilesBySeriesIds(message.Series.Select(s => s.Id).ToList()).Select(f => f.Id).ToList());

            _mediaFileRepository.DeleteForSeries(message.Series.Select(s => s.Id).ToList());
        }

        public static List<string> FilterExistingFiles(List<string> files, List<WorkFile> seriesFiles, Series series)
        {
            var seriesFilePaths = seriesFiles.Select(f => Path.Combine(series.Path, f.RelativePath)).ToList();

            if (!seriesFilePaths.Any())
            {
                return files;
            }

            return files.Except(seriesFilePaths, PathEqualityComparer.Instance).ToList();
        }
    }
}
