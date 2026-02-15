using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileService
    {
        ChapterFile Add(ChapterFile chapterFile);
        void Update(ChapterFile chapterFile);
        void Update(List<ChapterFile> chapterFiles);
        void Delete(ChapterFile chapterFile, DeleteMediaFileReason reason);
        List<ChapterFile> GetFilesBySeries(int seriesId);
        List<ChapterFile> GetFilesBySeriesIds(List<int> seriesIds);
        List<ChapterFile> GetFilesByVolume(int seriesId, int volumeNumber);
        List<ChapterFile> GetFiles(IEnumerable<int> ids);
        List<ChapterFile> GetFilesWithoutMediaInfo();
        List<string> FilterExistingFiles(List<string> files, Series series);
        ChapterFile Get(int id);
        List<ChapterFile> Get(IEnumerable<int> ids);
        List<ChapterFile> GetFilesWithRelativePath(int seriesId, string relativePath);
        List<ChapterFile> GetSplitFilesForChapter(int chapterId);
    }

    public class MediaFileService : IMediaFileService, IHandleAsync<SeriesDeletedEvent>
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly Logger _logger;

        public MediaFileService(IMediaFileRepository mediaFileRepository, IEventAggregator eventAggregator, Logger logger)
        {
            _mediaFileRepository = mediaFileRepository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public ChapterFile Add(ChapterFile chapterFile)
        {
            var addedFile = _mediaFileRepository.Insert(chapterFile);
            _eventAggregator.PublishEvent(new ChapterFileAddedEvent(addedFile));
            return addedFile;
        }

        public void Update(ChapterFile chapterFile)
        {
            _mediaFileRepository.Update(chapterFile);
        }

        public void Update(List<ChapterFile> chapterFiles)
        {
            _mediaFileRepository.UpdateMany(chapterFiles);
        }

        public void Delete(ChapterFile chapterFile, DeleteMediaFileReason reason)
        {
            // Little hack so we have the chapters and series attached for the event consumers
            chapterFile.Chapters.LazyLoad();
            chapterFile.Path = Path.Combine(chapterFile.Series.Value.Path, chapterFile.RelativePath);

            _mediaFileRepository.Delete(chapterFile);
            _eventAggregator.PublishEvent(new ChapterFileDeletedEvent(chapterFile, reason));
        }

        public List<ChapterFile> GetFilesBySeries(int seriesId)
        {
            return _mediaFileRepository.GetFilesBySeries(seriesId);
        }

        public List<ChapterFile> GetFilesBySeriesIds(List<int> seriesIds)
        {
            return _mediaFileRepository.GetFilesBySeriesIds(seriesIds);
        }

        public List<ChapterFile> GetFilesByVolume(int seriesId, int volumeNumber)
        {
            return _mediaFileRepository.GetFilesByVolume(seriesId, volumeNumber);
        }

        public List<ChapterFile> GetFiles(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<ChapterFile> GetFilesWithoutMediaInfo()
        {
            return _mediaFileRepository.GetFilesWithoutMediaInfo();
        }

        public List<string> FilterExistingFiles(List<string> files, Series series)
        {
            var seriesFiles = GetFilesBySeries(series.Id);

            return FilterExistingFiles(files, seriesFiles, series);
        }

        public ChapterFile Get(int id)
        {
            return _mediaFileRepository.Get(id);
        }

        public List<ChapterFile> Get(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<ChapterFile> GetFilesWithRelativePath(int seriesId, string relativePath)
        {
            return _mediaFileRepository.GetFilesWithRelativePath(seriesId, relativePath);
        }

        public List<ChapterFile> GetSplitFilesForChapter(int chapterId)
        {
            return _mediaFileRepository.GetSplitFilesForChapter(chapterId);
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            _mediaFileRepository.DeleteForSeries(message.Series.Select(s => s.Id).ToList());
        }

        public static List<string> FilterExistingFiles(List<string> files, List<ChapterFile> seriesFiles, Series series)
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
