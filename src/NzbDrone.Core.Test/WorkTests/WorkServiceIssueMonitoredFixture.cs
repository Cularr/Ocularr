using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkServiceIssueMonitoredFixture : CoreTest<WorkService>
    {
        private const int MagazineId = 2;
        private const int SeriesId = 1;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(MagazineId))
                  .Returns(new[] { 10, 11, 111, 12, 20, 21 }.Select(id => new Work { Id = id, SeriesId = MagazineId }).ToList());

            Mocker.GetMock<IWorkBindingRepository>()
                  .Setup(s => s.GetBySeriesId(MagazineId))
                  .Returns(new List<WorkBinding>
                  {
                      new WorkBinding { SeriesId = MagazineId, ParentWorkId = 10, ChildWorkId = 11 },
                      new WorkBinding { SeriesId = MagazineId, ParentWorkId = 11, ChildWorkId = 111 },
                      new WorkBinding { SeriesId = MagazineId, ParentWorkId = 10, ChildWorkId = 12 },
                      new WorkBinding { SeriesId = MagazineId, ParentWorkId = 20, ChildWorkId = 21 }
                  });
        }

        private void GivenIssues(params int[] ids)
        {
            var issues = ids.Select(id => new Work { Id = id, SeriesId = SeriesId, Kind = WorkKind.Magazine }).ToList();

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.IsAny<int>()))
                  .Returns<int>(id => issues.Single(w => w.Id == id));

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(issues);
        }

        private void VerifyMonitored(params int[] expected)
        {
            Mocker.GetMock<IWorkRepository>()
                  .Verify(v => v.SetMonitored(MagazineId, It.Is<IEnumerable<int>>(ids => ids.OrderBy(i => i).SequenceEqual(expected)), false), Times.Once());
        }

        [Test]
        public void should_cascade_monitored_from_issue_through_chapters_to_partial_chapters()
        {
            GivenIssues(10);

            Subject.SetWorkMonitored(10, false, MagazineId);

            VerifyMonitored(10, 11, 12, 111);
        }

        [Test]
        public void should_cascade_monitored_of_selected_issues_to_bound_works()
        {
            GivenIssues(10, 20);

            Subject.SetWorkMonitored(new[] { 10, 20 }, false, true, MagazineId);

            VerifyMonitored(10, 11, 12, 20, 21, 111);
        }

        [Test]
        public void should_not_cascade_from_issues_when_bound_works_excluded()
        {
            GivenIssues(10, 20);

            Subject.SetWorkMonitored(new[] { 10, 20 }, false, false, MagazineId);

            VerifyMonitored(10, 20);
        }
    }
}
