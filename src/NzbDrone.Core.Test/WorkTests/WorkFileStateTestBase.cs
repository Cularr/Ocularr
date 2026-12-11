using System;
using System.Linq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    public abstract class WorkFileStateTestBase : DbTest<WorkFileStateService, Work>
    {
        protected Work Volume1 { get; private set; }
        protected Work Volume2 { get; private set; }
        protected Work Omnibus { get; private set; }
        protected Work Chapter1 { get; private set; }
        protected Work Chapter2 { get; private set; }
        protected Work Chapter3 { get; private set; }
        protected Work Chapter4 { get; private set; }

        [SetUp]
        public void SetupWorks()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkFileWorkRepository>(Mocker.Resolve<WorkFileWorkRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());

            Volume1 = GivenWork(WorkKind.Volume, 1m);
            Volume2 = GivenWork(WorkKind.Volume, 2m);
            Omnibus = GivenWork(WorkKind.Volume, 1m);
            Chapter1 = GivenWork(WorkKind.Chapter, 1m);
            Chapter2 = GivenWork(WorkKind.Chapter, 2m);
            Chapter3 = GivenWork(WorkKind.Chapter, 3m);
            Chapter4 = GivenWork(WorkKind.Chapter, 4m);

            GivenBinding(Volume1, Chapter1, Chapter2);
            GivenBinding(Volume2, Chapter3, Chapter4);
            GivenBinding(Omnibus, Chapter1, Chapter2, Chapter3, Chapter4);
        }

        protected Work GivenWork(WorkKind kind, decimal number)
        {
            return Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = kind, Number = number });
        }

        protected void GivenBinding(Work parent, params Work[] children)
        {
            foreach (var child in children)
            {
                Db.Insert(new WorkBinding { SeriesId = 1, ParentWorkId = parent.Id, ChildWorkId = child.Id });
            }
        }

        protected WorkCollection GivenCollection(bool monitored, params Work[] works)
        {
            var collection = Db.Insert(new WorkCollection { SeriesId = 1, Kind = WorkKind.Volume, Monitored = monitored });

            foreach (var work in works)
            {
                Db.Insert(new WorkCollectionMember { SeriesId = 1, CollectionId = collection.Id, WorkId = work.Id });
            }

            return collection;
        }

        protected void GivenFile(params Work[] works)
        {
            GivenChapterPartFile(null, null, works);
        }

        protected void GivenChapterPartFile(int? part, int? total, params Work[] works)
        {
            var file = Db.Insert(new WorkFile { SeriesId = 1, Quality = new QualityModel(), Languages = new(), RelativePath = Guid.NewGuid().ToString(), IsChapterPart = part.HasValue, ChapterPart = part, ChapterPartTotal = total });

            foreach (var work in works)
            {
                Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
            }
        }

        protected WorkFileState StateOf(Work work)
        {
            return Db.All<Work>().Single(w => w.Id == work.Id).FileState;
        }
    }
}
