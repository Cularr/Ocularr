using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IChapterFileChapterRepository : IBasicRepository<ChapterFileChapter>
    {
        List<ChapterFileChapter> GetByChapterFileId(int chapterFileId);
        List<ChapterFileChapter> GetByChapterId(int chapterId);
        void DeleteByChapterFileId(int chapterFileId);
        void DeleteByChapterId(int chapterId);
        void SetChapterFileChapters(int chapterFileId, List<int> chapterIds);
    }

    public class ChapterFileChapterRepository : BasicRepository<ChapterFileChapter>, IChapterFileChapterRepository
    {
        public ChapterFileChapterRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<ChapterFileChapter> GetByChapterFileId(int chapterFileId)
        {
            return Query(x => x.ChapterFileId == chapterFileId);
        }

        public List<ChapterFileChapter> GetByChapterId(int chapterId)
        {
            return Query(x => x.ChapterId == chapterId);
        }

        public void DeleteByChapterFileId(int chapterFileId)
        {
            Delete(x => x.ChapterFileId == chapterFileId);
        }

        public void DeleteByChapterId(int chapterId)
        {
            Delete(x => x.ChapterId == chapterId);
        }

        public void SetChapterFileChapters(int chapterFileId, List<int> chapterIds)
        {
            DeleteByChapterFileId(chapterFileId);

            var links = chapterIds.Select(chapterId => new ChapterFileChapter
            {
                ChapterFileId = chapterFileId,
                ChapterId = chapterId
            }).ToList();

            InsertMany(links);
        }
    }
}
