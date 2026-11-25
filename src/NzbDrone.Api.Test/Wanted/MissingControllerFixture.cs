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
    public class MissingControllerFixture : TestBase<MissingController>
    {
        private PagingSpec<Work> _spec;
        private bool? _includeSpecials;

        [SetUp]
        public void Setup()
        {
            _spec = null;
            _includeSpecials = null;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.WorksWithoutFiles(It.IsAny<PagingSpec<Work>>(), It.IsAny<bool>(), It.IsAny<HashSet<int>>()))
                  .Callback<PagingSpec<Work>, bool, HashSet<int>>((p, i, _) =>
                  {
                      _spec = p;
                      _includeSpecials = i;
                  })
                  .Returns<PagingSpec<Work>, bool, HashSet<int>>((p, _, _) =>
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
        public void should_filter_missing_by_ordering()
        {
            Subject.GetMissingWorks(Paging(), ordering: new List<Order> { Order.Sequential }, includeSubresources: []);

            Matches(Order.Sequential).Should().BeTrue();
            Matches(Order.Hierarchical).Should().BeFalse();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_pass_include_specials_to_missing_query(bool includeSpecials)
        {
            Subject.GetMissingWorks(Paging(), includeSpecials: includeSpecials, includeSubresources: []);

            _includeSpecials.Should().Be(includeSpecials);
        }

        [Test]
        public void should_filter_missing_by_kind()
        {
            Subject.GetMissingWorks(Paging(), kind: new List<WorkKind> { WorkKind.Volume }, includeSubresources: []);

            Matches(Order.Hierarchical, WorkKind.Volume).Should().BeTrue();
            Matches(Order.Hierarchical, WorkKind.Chapter).Should().BeFalse();
        }
    }
}
