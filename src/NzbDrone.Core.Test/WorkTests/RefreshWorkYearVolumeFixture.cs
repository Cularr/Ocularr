using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class RefreshWorkYearVolumeFixture : RefreshWorkDbTestBase
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IEditionSelectionService>(Mocker.Resolve<EditionSelectionService>());
        }

        [Test]
        public void should_not_store_collection_of_year_volumes()
        {
            var yearVolume = Guid.NewGuid();
            var issue = Guid.NewGuid();
            var issues = Guid.NewGuid();
            _series.Ordering = Order.Hierarchical;

            Subject.RefreshWorks(_series, new SeriesInfo
            {
                Series = _series,
                Works = new List<Work>
                {
                    new() { ForeignWorkId = yearVolume, Kind = WorkKind.Volume, Number = 2026, Title = "2026" },
                    new() { ForeignWorkId = issue, Kind = WorkKind.Magazine, Number = 1, Title = "Issue 1" }
                },
                Bindings = new List<ForeignWorkBinding> { new(yearVolume, issue) },
                Collections = new List<ForeignWorkCollection>
                {
                    new(new WorkCollection { ForeignCollectionId = issues, Kind = WorkKind.Magazine }, new List<Guid> { issue }),
                    new(new WorkCollection { ForeignCollectionId = Guid.NewGuid(), Kind = WorkKind.Volume }, new List<Guid> { yearVolume })
                }
            });

            var stored = Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id);

            stored.Should().ContainSingle(c => c.ForeignCollectionId == issues);
            _series.SelectedCollectionId.Should().Be(stored[0].Id);
        }
    }
}
