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
    public class SharedWorkCoverageFixture : DbTest<WorkService, Work>
    {
        private const int SeriesId = 1;
        private const int MagazineId = 2;

        private Work _shared;
        private WorkFile _issueFile;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<ISharedWorkNeighbourhood>(Mocker.Resolve<SharedWorkNeighbourhood>());

            var volume = GivenWork(SeriesId, WorkKind.Volume, 81m, WorkFileState.Partial);
            _shared = GivenWork(SeriesId, WorkKind.Chapter, 809m, WorkFileState.Indirect);
            var chapter = GivenWork(SeriesId, WorkKind.Chapter, 810m, WorkFileState.Missing);
            var issue = GivenWork(MagazineId, WorkKind.Magazine, 1m, WorkFileState.Direct);

            Mocker.Resolve<WorkRepository>().InsertLinks(new[] { new Work { Id = _shared.Id, SeriesId = MagazineId } });

            Db.Insert(new WorkBinding { SeriesId = SeriesId, ParentWorkId = volume.Id, ChildWorkId = _shared.Id });
            Db.Insert(new WorkBinding { SeriesId = SeriesId, ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
            Db.Insert(new WorkBinding { SeriesId = MagazineId, ParentWorkId = issue.Id, ChildWorkId = _shared.Id });

            _issueFile = Db.Insert(new WorkFile { SeriesId = MagazineId, Quality = new QualityModel(), Languages = new(), RelativePath = "No.1 2016.cbz" });
            Db.Insert(new WorkFileWork { WorkFileId = _issueFile.Id, WorkId = issue.Id });
        }

        private Work GivenWork(int seriesId, WorkKind kind, decimal number, WorkFileState state)
        {
            return Db.Insert(new Work { SeriesId = seriesId, ForeignWorkId = Guid.NewGuid(), Kind = kind, Number = number, FileState = state });
        }

        [Test]
        public void should_cover_shared_chapter_with_issue_file_of_other_series()
        {
            var chapter = Subject.GetWorks(SeriesId, new[] { _shared.Id });

            var coverage = Subject.GetCoverage(chapter);

            coverage.Units.Single().Files.Select(f => f.Id).Should().Equal(_issueFile.Id);
            coverage.Units.Single().Work.SeriesId.Should().Be(SeriesId);
        }

        [Test]
        public void should_keep_works_of_requested_series_in_series_works()
        {
            var seriesWorks = Subject.GetSharedSeriesWorks(SeriesId);

            seriesWorks.Works.Single(w => w.Id == _shared.Id).SeriesId.Should().Be(SeriesId);
            seriesWorks.Works.Should().OnlyHaveUniqueItems(w => w.Id);
            seriesWorks.Bindings.Should().HaveCount(3);
        }
    }
}
