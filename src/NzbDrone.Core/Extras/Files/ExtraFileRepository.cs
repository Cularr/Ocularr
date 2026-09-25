using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Extras.Files
{
    public interface IExtraFileRepository<TExtraFile> : IBasicRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        void DeleteForSeriesIds(List<int> seriesIds);
        void DeleteForVolume(int seriesId, int volumeNumber);
        void DeleteForChapterFile(int chapterFileId);
        List<TExtraFile> GetFilesBySeries(int seriesId);
        List<TExtraFile> GetFilesByVolume(int seriesId, int volumeNumber);
        List<TExtraFile> GetFilesByChapterFile(int chapterFileId);
        TExtraFile FindByPath(int seriesId, string path);
    }

    public class ExtraFileRepository<TExtraFile> : BasicRepository<TExtraFile>, IExtraFileRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        public ExtraFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public void DeleteForSeriesIds(List<int> seriesIds)
        {
            Delete(c => seriesIds.Contains(c.SeriesId));
        }

        public void DeleteForVolume(int seriesId, int volumeNumber)
        {
            Delete(c => c.SeriesId == seriesId && c.VolumeNumber == volumeNumber);
        }

        public void DeleteForChapterFile(int chapterFileId)
        {
            Delete(c => c.ChapterFileId == chapterFileId);
        }

        public List<TExtraFile> GetFilesBySeries(int seriesId)
        {
            return Query(c => c.SeriesId == seriesId);
        }

        public List<TExtraFile> GetFilesByVolume(int seriesId, int volumeNumber)
        {
            return Query(c => c.SeriesId == seriesId && c.VolumeNumber == volumeNumber);
        }

        public List<TExtraFile> GetFilesByChapterFile(int chapterFileId)
        {
            return Query(c => c.ChapterFileId == chapterFileId);
        }

        public TExtraFile FindByPath(int seriesId, string path)
        {
            return Query(c => c.SeriesId == seriesId && c.RelativePath == path).SingleOrDefault();
        }
    }
}
