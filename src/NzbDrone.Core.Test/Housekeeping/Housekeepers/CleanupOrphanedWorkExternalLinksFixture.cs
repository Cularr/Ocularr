using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedWorkExternalLinksFixture : DbTest<CleanupOrphanedWorkExternalLinks, WorkExternalLink>
    {
        [Test]
        public void should_delete_links_of_missing_works()
        {
            Db.Insert(Builder<WorkExternalLink>.CreateNew().With(l => l.WorkId = 999).BuildNew());

            Subject.Clean();

            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_keep_links_of_existing_works()
        {
            var work = Db.Insert(Builder<Work>.CreateNew().BuildNew());

            Db.Insert(Builder<WorkExternalLink>.CreateNew().With(l => l.WorkId = work.Id).BuildNew());
            Db.Insert(Builder<WorkExternalLink>.CreateNew().With(l => l.WorkId = 999).BuildNew());

            Subject.Clean();

            AllStoredModels.Should().ContainSingle().Which.WorkId.Should().Be(work.Id);
        }
    }
}
