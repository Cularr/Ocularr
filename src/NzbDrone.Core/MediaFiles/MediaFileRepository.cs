using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileRepository : IBasicRepository<WorkFile>
    {
        List<WorkFile> GetFilesBySeries(int seriesId);
        List<WorkFile> GetFilesBySeriesIds(List<int> seriesIds);
        List<WorkFile> GetFilesByWork(int workId);
        List<WorkFile> GetFilesByWorks(List<int> workIds);
        List<WorkFileAssociation> GetFilesWithWorkIds(List<int> workIds);
        List<WorkFile> GetFilesByVolume(int seriesId, int volumeNumber);
        List<WorkFile> GetFilesWithoutMediaInfo();
        List<WorkFile> GetFilesWithRelativePath(int seriesId, string relativePath);
        List<WorkFile> GetDamagedFiles();
        void DeleteForSeries(List<int> seriesIds);
    }

    public class MediaFileRepository : BasicRepository<WorkFile>, IMediaFileRepository
    {
        public MediaFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkFile> GetDamagedFiles()
        {
            return Query(c => c.IsDamaged == true).ToList();
        }

        public List<WorkFile> GetFilesBySeries(int seriesId)
        {
            var files = Query(c => c.SeriesId == seriesId).ToList();

            LoadWorks(files, seriesId);

            return files;
        }

        public List<WorkFile> GetFilesBySeriesIds(List<int> seriesIds)
        {
            return Query(c => seriesIds.Contains(c.SeriesId)).ToList();
        }

        public List<WorkFile> GetFilesByWork(int workId)
        {
            return Query(Builder().Join<WorkFile, WorkFileWork>((f, l) => f.Id == l.WorkFileId)
                                  .Where<WorkFileWork>(l => l.WorkId == workId));
        }

        public List<WorkFile> GetFilesByWorks(List<int> workIds)
        {
            return Query(Builder().Join<WorkFile, WorkFileWork>((f, l) => f.Id == l.WorkFileId)
                                  .Where<WorkFileWork>(l => workIds.Contains(l.WorkId)))
                .DistinctBy(f => f.Id)
                .ToList();
        }

        public List<WorkFile> GetFilesByVolume(int seriesId, int volumeNumber)
        {
            return Query(c => c.SeriesId == seriesId && c.VolumeNumber == volumeNumber).ToList();
        }

        public List<WorkFileAssociation> GetFilesWithWorkIds(List<int> workIds)
        {
            var files = new List<WorkFileAssociation>();
            var builder = Builder().Join<WorkFile, WorkFileWork>((f, l) => f.Id == l.WorkFileId)
                                   .Where<WorkFileWork>(l => workIds.Contains(l.WorkId));

            _database.QueryJoined<WorkFile, WorkFileWork>(builder, (file, link) =>
            {
                files.Add(new WorkFileAssociation(link.WorkId, file));
                return file;
            }).ToList();

            return files;
        }

        public List<WorkFile> GetFilesWithoutMediaInfo()
        {
            return Query(c => c.MediaInfo == null).ToList();
        }

        public List<WorkFile> GetFilesWithRelativePath(int seriesId, string relativePath)
        {
            return Query(c => c.SeriesId == seriesId && c.RelativePath == relativePath)
                        .ToList();
        }

        public void DeleteForSeries(List<int> seriesIds)
        {
            Delete(x => seriesIds.Contains(x.SeriesId));
        }

        private void LoadWorks(List<WorkFile> files, int seriesId)
        {
            var links = _database.Query<WorkFileWork>(new SqlBuilder(_database.DatabaseType)
                .Join<WorkFileWork, WorkFile>((l, f) => l.WorkFileId == f.Id)
                .Where<WorkFile>(f => f.SeriesId == seriesId)).ToList();

            var workIds = links.Select(l => l.WorkId).Distinct().ToList();
            var builder = new SqlBuilder(_database.DatabaseType)
                .Where<Work>(w => workIds.Contains(w.Id));
            var works = workIds.Count == 0
                ? new Dictionary<int, Work>()
                : _database.Query<Work>(builder).ToDictionary(w => w.Id);

            var workIdsByFile = links.ToLookup(l => l.WorkFileId, l => l.WorkId);

            foreach (var file in files)
            {
                file.Works = new LazyLoaded<List<Work>>(workIdsByFile[file.Id].Where(works.ContainsKey).Select(id => works[id]).ToList());
            }
        }
    }
}
