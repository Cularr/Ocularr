using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;
using NzbDrone.SignalR;
using Ocularr.Api.V1.Wanted;
using Ocularr.Http;

namespace NzbDrone.Api.Test.Wanted
{
    [TestFixture]
    public class WantedControllerFixture
    {
        private Mock<IWorkService> _workService;
        private Mock<IWorkCutoffService> _cutoffService;
        private PagingSpec<Work> _spec;
        private bool? _includeSpecials;

        [SetUp]
        public void Setup()
        {
            _spec = null;
            _includeSpecials = null;
            _workService = new Mock<IWorkService>();
            _workService.Setup(s => s.WorksWithoutFiles(It.IsAny<PagingSpec<Work>>(), It.IsAny<bool>(), It.IsAny<HashSet<int>>()))
                        .Callback<PagingSpec<Work>, bool, HashSet<int>>((p, i, _) =>
                        {
                            _spec = p;
                            _includeSpecials = i;
                        })
                        .Returns<PagingSpec<Work>, bool, HashSet<int>>((p, _, _) => Empty(p));

            _cutoffService = new Mock<IWorkCutoffService>();
            _cutoffService.Setup(s => s.WorksWhereCutoffUnmet(It.IsAny<PagingSpec<Work>>(), It.IsAny<HashSet<int>>(), It.IsAny<List<int>>()))
                          .Callback<PagingSpec<Work>, HashSet<int>, List<int>>((p, _, _) => _spec = p)
                          .Returns<PagingSpec<Work>, HashSet<int>, List<int>>((p, _, _) => Empty(p));
        }

        private static PagingSpec<Work> Empty(PagingSpec<Work> spec)
        {
            spec.Records = new List<Work>();

            return spec;
        }

        private MissingController Missing()
        {
            return new MissingController(_workService.Object, Mock.Of<ISeriesService>(), Mock.Of<IUpgradableSpecification>(), Mock.Of<ICustomFormatCalculationService>(), Mock.Of<IMediaFileService>(), Mock.Of<IBroadcastSignalRMessage>());
        }

        private CutoffController Cutoff()
        {
            return new CutoffController(_cutoffService.Object, _workService.Object, Mock.Of<ISeriesService>(), Mock.Of<IUpgradableSpecification>(), Mock.Of<ICustomFormatCalculationService>(), Mock.Of<IMediaFileService>(), Mock.Of<IBroadcastSignalRMessage>());
        }

        private static PagingRequestResource Paging()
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
            Missing().GetMissingWorks(Paging(), ordering: new List<Order> { Order.Sequential }, includeSubresources: []);

            Matches(Order.Sequential).Should().BeTrue();
            Matches(Order.Hierarchical).Should().BeFalse();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_pass_include_specials_to_missing_query(bool includeSpecials)
        {
            Missing().GetMissingWorks(Paging(), includeSpecials: includeSpecials, includeSubresources: []);

            _includeSpecials.Should().Be(includeSpecials);
        }

        [Test]
        public void should_filter_missing_by_kind()
        {
            Missing().GetMissingWorks(Paging(), kind: new List<WorkKind> { WorkKind.Volume }, includeSubresources: []);

            Matches(Order.Hierarchical, WorkKind.Volume).Should().BeTrue();
            Matches(Order.Hierarchical, WorkKind.Chapter).Should().BeFalse();
        }

        [Test]
        public void should_filter_cutoff_unmet_by_kind()
        {
            Cutoff().GetCutoffUnmetWorks(Paging(), kind: new List<WorkKind> { WorkKind.Chapter }, includeSubresources: []);

            Matches(Order.Hierarchical, WorkKind.Chapter).Should().BeTrue();
            Matches(Order.Hierarchical, WorkKind.Volume).Should().BeFalse();
        }

        [Test]
        public void should_filter_cutoff_unmet_by_ordering()
        {
            Cutoff().GetCutoffUnmetWorks(Paging(), ordering: new List<Order> { Order.Chronological }, includeSubresources: []);

            Matches(Order.Chronological).Should().BeTrue();
            Matches(Order.Sequential).Should().BeFalse();
        }
    }
}
