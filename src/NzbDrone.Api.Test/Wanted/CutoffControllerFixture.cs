using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Wanted;
using Ocularr.Http;

namespace NzbDrone.Api.Test.Wanted
{
    [TestFixture]
    public class CutoffControllerFixture : TestBase<CutoffController>
    {
        private PagingSpec<Work> _spec;

        [SetUp]
        public void Setup()
        {
            _spec = null;

            Mocker.GetMock<IWorkCutoffService>()
                  .Setup(s => s.WorksWhereCutoffUnmet(It.IsAny<PagingSpec<Work>>(), It.IsAny<HashSet<int>>(), It.IsAny<List<int>>()))
                  .Callback<PagingSpec<Work>, HashSet<int>, List<int>>((p, _, _) => _spec = p)
                  .Returns<PagingSpec<Work>, HashSet<int>, List<int>>((p, _, _) =>
                  {
                      p.Records = new List<Work>();

                      return p;
                  });
        }

        private PagingRequestResource Paging()
        {
            return new PagingRequestResource { Page = 1, PageSize = 10 };
        }

        private bool Matches(Order ordering, WorkKind kind = WorkKind.Chapter)
        {
            var work = new Work { Monitored = true, Kind = kind, Series = new NzbDrone.Core.Comic.Series { Monitored = true, Ordering = ordering } };

            return _spec.FilterExpressions.All(f => f.Compile()(work));
        }

        [Test]
        public void should_filter_cutoff_unmet_by_kind()
        {
            Subject.GetCutoffUnmetWorks(Paging(), kind: new List<WorkKind> { WorkKind.Chapter }, includeSubresources: []);

            Matches(Order.Hierarchical, WorkKind.Chapter).Should().BeTrue();
            Matches(Order.Hierarchical, WorkKind.Volume).Should().BeFalse();
        }

        [Test]
        public void should_filter_cutoff_unmet_by_ordering()
        {
            Subject.GetCutoffUnmetWorks(Paging(), ordering: new List<Order> { Order.Chronological }, includeSubresources: []);

            Matches(Order.Chronological).Should().BeTrue();
            Matches(Order.Sequential).Should().BeFalse();
        }
    }
}
