using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedChaptersFixture : DbTest<CleanupOrphanedChapters, Chapter>
    {
        [Test]
        public void should_delete_orphaned_chapters()
        {
            var chapter = Builder<Chapter>.CreateNew()
                                          .BuildNew();

            Db.Insert(chapter);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_chapters()
        {
            var series = Builder<Series>.CreateNew()
                                        .BuildNew();

            Db.Insert(series);

            var chapters = Builder<Chapter>.CreateListOfSize(2)
                                          .TheFirst(1)
                                          .With(e => e.SeriesId = series.Id)
                                          .BuildListOfNew();

            Db.InsertMany(chapters);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.SeriesId == series.Id);
        }
    }
}
