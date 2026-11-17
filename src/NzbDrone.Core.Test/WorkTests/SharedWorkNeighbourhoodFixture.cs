using System;
using System.Collections.Generic;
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
    public class SharedWorkNeighbourhoodFixture : DbTest<WorkService, Work>
    {
        private const int SeriesId = 1;
        private const int MagazineId = 2;

        private Work _volume;
        private List<Work> _chapters;
        private Work _firstIssue;
        private Work _secondIssue;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<ISharedWorkNeighbourhood>(Mocker.Resolve<SharedWorkNeighbourhood>());

            _volume = GivenWork(SeriesId, WorkKind.Volume, 81m, WorkFileState.Partial);
            _chapters = Enumerable.Range(1, 6).Select(n => GivenWork(SeriesId, WorkKind.Chapter, 800m + n, n is 2 or 4 ? WorkFileState.Direct : WorkFileState.Indirect)).ToList();
            _firstIssue = GivenWork(MagazineId, WorkKind.Magazine, 1m, WorkFileState.Direct);
            _secondIssue = GivenWork(MagazineId, WorkKind.Magazine, 2m, WorkFileState.Missing);

            Mocker.Resolve<WorkRepository>().InsertLinks(_chapters.Select(c => new Work { Id = c.Id, SeriesId = MagazineId }));

            foreach (var chapter in _chapters)
            {
                var issue = chapter.Number < 804m ? _firstIssue : _secondIssue;

                Db.Insert(new WorkBinding { SeriesId = SeriesId, ParentWorkId = _volume.Id, ChildWorkId = chapter.Id });
                Db.Insert(new WorkBinding { SeriesId = MagazineId, ParentWorkId = issue.Id, ChildWorkId = chapter.Id });
            }

            GivenFile(MagazineId, _firstIssue);
            GivenFile(SeriesId, _chapters[1]);
            GivenFile(SeriesId, _chapters[3]);
        }

        private Work GivenWork(int seriesId, WorkKind kind, decimal number, WorkFileState state)
        {
            return Db.Insert(new Work { SeriesId = seriesId, ForeignWorkId = Guid.NewGuid(), Kind = kind, Number = number, FileState = state });
        }

        private void GivenFile(int seriesId, Work work)
        {
            var file = Db.Insert(new WorkFile { SeriesId = seriesId, Quality = new QualityModel(), Languages = new(), RelativePath = $"{work.Id}.cbz" });
            Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
        }

        private (List<int> Files, List<int> Blocking) Coverage(List<Work> works, SeriesWorks seriesWorks)
        {
            var coverage = WorkCoverage.Build(works, seriesWorks, f => Mocker.Resolve<WorkRepository>().GetByWorkFileId(f.Id));

            return (coverage.Files.Select(f => f.Id).OrderBy(id => id).ToList(), coverage.BlockingFiles.Select(f => f.Id).OrderBy(id => id).ToList());
        }

        [Test]
        public void should_load_only_neighbouring_works_of_other_series()
        {
            var subject = Subject.GetWorks(SeriesId, new[] { _chapters[0].Id });

            var seriesWorks = Subject.GetSharedSeriesWorks(SeriesId, subject);

            seriesWorks.Works.Select(w => w.Id).Should().Contain(_firstIssue.Id).And.NotContain(_secondIssue.Id);
            seriesWorks.Works.Select(w => w.Id).Should().Contain(_chapters.Select(c => c.Id));
            seriesWorks.Bindings.Should().NotContain(b => b.ParentWorkId == _secondIssue.Id);
            seriesWorks.Bindings.Where(b => b.ParentWorkId == _firstIssue.Id).Should().HaveCount(3);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        [TestCase(-1)]
        public void should_cover_like_the_full_graph(int chapter)
        {
            var ids = chapter < 0 ? new[] { _volume.Id } : new[] { _chapters[chapter].Id };
            var subject = Subject.GetWorks(SeriesId, ids);

            var full = Coverage(subject, Subject.GetSharedSeriesWorks(SeriesId));
            var neighbourhood = Coverage(subject, Subject.GetSharedSeriesWorks(SeriesId, subject));

            neighbourhood.Files.Should().Equal(full.Files);
            neighbourhood.Blocking.Should().Equal(full.Blocking);
        }

        private List<Work> GivenPartials(Work chapter)
        {
            var partials = new[] { 1, 2 }.Select(n => GivenWork(SeriesId, WorkKind.PartialChapter, chapter.Number.Value + (n / 10m), WorkFileState.Direct)).ToList();

            foreach (var partial in partials)
            {
                Db.Insert(new WorkBinding { SeriesId = SeriesId, ParentWorkId = chapter.Id, ChildWorkId = partial.Id });
                GivenFile(SeriesId, partial);
            }

            return partials;
        }

        private void VerifyMagazineCoverage(Work chapter, List<Work> partials)
        {
            var subject = Subject.GetWorks(MagazineId, new[] { chapter.Id });
            var neighbourhood = Subject.GetSharedSeriesWorks(MagazineId, subject);

            neighbourhood.Works.Select(w => w.Id).Should().Contain(partials.Select(p => p.Id));
            Coverage(subject, neighbourhood).Should().BeEquivalentTo(Coverage(subject, Subject.GetSharedSeriesWorks(MagazineId)));
        }

        [Test]
        public void should_load_children_of_shared_chapters_below_a_foreign_parent()
        {
            var partials = GivenPartials(_chapters[0]);

            VerifyMagazineCoverage(_chapters[0], partials);
        }

        [Test]
        public void should_load_foreign_children_of_shared_chapters_without_foreign_parent()
        {
            var chapter = GivenWork(SeriesId, WorkKind.Chapter, 900m, WorkFileState.Indirect);
            Mocker.Resolve<WorkRepository>().InsertLinks(new[] { new Work { Id = chapter.Id, SeriesId = MagazineId } });
            Db.Insert(new WorkBinding { SeriesId = MagazineId, ParentWorkId = _firstIssue.Id, ChildWorkId = chapter.Id });
            var partials = GivenPartials(chapter);

            VerifyMagazineCoverage(chapter, partials);
        }
    }
}
