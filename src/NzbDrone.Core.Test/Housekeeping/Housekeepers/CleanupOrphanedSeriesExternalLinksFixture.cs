using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedSeriesExternalLinksFixture : DbTest<CleanupOrphanedSeriesExternalLinks, ExternalLink>
    {
        [Test]
        public void should_delete_orphaned_external_links()
        {
            var link = Builder<ExternalLink>.CreateNew()
                                            .BuildNew();

            Db.Insert(link);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_external_links()
        {
            var series = Builder<Series>.CreateNew()
                                        .BuildNew();

            Db.Insert(series);

            var links = Builder<ExternalLink>.CreateListOfSize(2)
                                             .TheFirst(1)
                                             .With(e => e.SeriesId = series.Id)
                                             .BuildListOfNew();

            Db.InsertMany(links);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.SeriesId == series.Id);
        }
    }
}
