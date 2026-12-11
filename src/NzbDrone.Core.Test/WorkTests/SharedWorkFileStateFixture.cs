using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class SharedWorkFileStateFixture : DbTest<WorkFileStateService, Work>
    {
        private const int SeriesId = 1;
        private const int MagazineId = 2;
        private const int OtherId = 3;

        private Work _volume;
        private Work _shared;
        private Work _chapter;
        private Work _issue;
        private Work _printed;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkFileWorkRepository>(Mocker.Resolve<WorkFileWorkRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());

            _volume = GivenWork(SeriesId, WorkKind.Volume, 81m);
            _shared = GivenWork(SeriesId, WorkKind.Chapter, 809m);
            _chapter = GivenWork(SeriesId, WorkKind.Chapter, 810m);
            _issue = GivenWork(MagazineId, WorkKind.Magazine, 1m);
            _printed = GivenWork(MagazineId, WorkKind.Chapter, 76m);

            Mocker.Resolve<WorkRepository>().InsertLinks(new[] { new Work { Id = _shared.Id, SeriesId = MagazineId } });

            GivenBinding(SeriesId, _volume, _shared, _chapter);
            GivenBinding(MagazineId, _issue, _shared, _printed);

            GivenWork(OtherId, WorkKind.Chapter, 1m);
        }

        private Work GivenWork(int seriesId, WorkKind kind, decimal number)
        {
            return Db.Insert(new Work { SeriesId = seriesId, ForeignWorkId = Guid.NewGuid(), Kind = kind, Number = number });
        }

        private void GivenBinding(int seriesId, Work parent, params Work[] children)
        {
            foreach (var child in children)
            {
                Db.Insert(new WorkBinding { SeriesId = seriesId, ParentWorkId = parent.Id, ChildWorkId = child.Id });
            }
        }

        private void GivenFile(int seriesId, params Work[] works)
        {
            var file = Db.Insert(new WorkFile { SeriesId = seriesId, Quality = new QualityModel(), Languages = new(), RelativePath = Guid.NewGuid().ToString() });

            foreach (var work in works)
            {
                Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
            }
        }

        private void GivenChapterPartFile(int seriesId, string group, int part, int total, Work work)
        {
            var file = Db.Insert(new WorkFile { SeriesId = seriesId, Quality = new QualityModel(), Languages = new(), RelativePath = Guid.NewGuid().ToString(), ReleaseGroup = group, IsChapterPart = true, ChapterPart = part, ChapterPartTotal = total });

            Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
        }

        private WorkFileState StateOf(Work work)
        {
            return Db.All<Work>().Single(w => w.Id == work.Id).FileState;
        }

        [Test]
        public void should_keep_shared_work_held_when_magazine_without_file_recalculates()
        {
            GivenFile(SeriesId, _shared);

            Subject.Recalculate(SeriesId);
            Subject.Recalculate(MagazineId);

            StateOf(_shared).Should().Be(WorkFileState.Direct);
            StateOf(_issue).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_hold_shared_chapter_through_issue_file_in_its_series()
        {
            GivenFile(MagazineId, _issue);

            Subject.Recalculate(MagazineId);

            StateOf(_shared).Should().Be(WorkFileState.Indirect);
            StateOf(_printed).Should().Be(WorkFileState.Indirect);
            StateOf(_volume).Should().Be(WorkFileState.Partial);
        }

        [Test]
        public void should_keep_complete_chapter_part_set_direct_despite_chapter_part_file_in_other_series()
        {
            GivenChapterPartFile(SeriesId, "GroupA", 1, 2, _shared);
            GivenChapterPartFile(SeriesId, "GroupA", 2, 2, _shared);
            GivenChapterPartFile(MagazineId, "GroupB", 1, 2, _shared);

            Subject.Recalculate(SeriesId);

            StateOf(_shared).Should().Be(WorkFileState.Direct);
        }

        [Test]
        public void should_recalculate_series_that_stopped_sharing_works()
        {
            GivenFile(MagazineId, _issue);
            Subject.Recalculate(MagazineId);
            StateOf(_shared).Should().Be(WorkFileState.Indirect);

            var previouslySharing = Subject.GetSharingSeriesIds(MagazineId);

            Db.Delete(Db.All<WorkBinding>().Single(b => b.SeriesId == MagazineId && b.ChildWorkId == _shared.Id));
            Db.Delete(Db.All<WorkLink>().Single(l => l.SeriesId == MagazineId && l.WorkId == _shared.Id));

            Subject.Recalculate(MagazineId, previouslySharing);

            StateOf(_shared).Should().Be(WorkFileState.Missing);
            StateOf(_volume).Should().Be(WorkFileState.Missing);
        }

        [Test]
        public void should_hold_volume_through_files_of_other_series()
        {
            GivenFile(MagazineId, _issue);
            GivenFile(SeriesId, _chapter);

            Subject.Recalculate(SeriesId);

            StateOf(_volume).Should().Be(WorkFileState.Indirect);
        }
    }
}
