using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileRepository : IBasicRepository<ChapterFile>
    {
        List<ChapterFile> GetFilesBySeries(int seriesId);
        List<ChapterFile> GetFilesBySeriesIds(List<int> seriesIds);
        List<ChapterFile> GetFilesByVolume(int seriesId, int volumeNumber);
        List<ChapterFile> GetFilesWithoutMediaInfo();
        List<ChapterFile> GetFilesWithRelativePath(int seriesId, string relativePath);
        List<ChapterFile> GetSplitFilesForChapter(int chapterId);
        void DeleteForSeries(List<int> seriesIds);
    }

    public class MediaFileRepository : BasicRepository<ChapterFile>, IMediaFileRepository
    {
        public MediaFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<ChapterFile> GetFilesBySeries(int seriesId)
        {
            return Query(c => c.SeriesId == seriesId).ToList();
        }

        public List<ChapterFile> GetFilesBySeriesIds(List<int> seriesIds)
        {
            return Query(c => seriesIds.Contains(c.SeriesId)).ToList();
        }

        public List<ChapterFile> GetFilesByVolume(int seriesId, int volumeNumber)
        {
            return Query(c => c.SeriesId == seriesId && c.VolumeNumber == volumeNumber).ToList();
        }

        public List<ChapterFile> GetFilesWithoutMediaInfo()
        {
            return Query(c => c.MediaInfo == null).ToList();
        }

        public List<ChapterFile> GetFilesWithRelativePath(int seriesId, string relativePath)
        {
            return Query(c => c.SeriesId == seriesId && c.RelativePath == relativePath)
                        .ToList();
        }

        public void DeleteForSeries(List<int> seriesIds)
        {
            Delete(x => seriesIds.Contains(x.SeriesId));
        }

        public List<ChapterFile> GetSplitFilesForChapter(int chapterId)
        {
            var builder = Builder()
                .Join<ChapterFile, ChapterFileChapter>((cf, cfc) => cf.Id == cfc.ChapterFileId)
                .Where<ChapterFileChapter>(cfc => cfc.ChapterId == chapterId);

            return Query(builder).ToList();
        }
    }
}
