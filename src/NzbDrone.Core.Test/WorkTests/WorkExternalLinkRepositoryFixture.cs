using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkExternalLinkRepositoryFixture : DbTest<WorkExternalLinkRepository, WorkExternalLink>
    {
        [SetUp]
        public void Setup()
        {
            Db.InsertMany(new List<WorkExternalLink>
            {
                new WorkExternalLink { WorkId = 1, Name = "Comic Vine", ExternalId = "140529", Url = "https://comicvine.gamespot.com/issue/4000-140529/" },
                new WorkExternalLink { WorkId = 1, Name = "OpenTome", ExternalId = "abc-1" },
                new WorkExternalLink { WorkId = 2, Name = "Metron", ExternalId = "140529" }
            });
        }

        [Test]
        public void should_get_links_by_work_ids()
        {
            Subject.GetByWorkIds(new List<int> { 1 }).Should().HaveCount(2).And.OnlyContain(l => l.WorkId == 1);
        }

        [Test]
        public void should_store_link_without_url()
        {
            Subject.GetByWorkIds(new List<int> { 1 }).Should().ContainSingle(l => l.Name == "OpenTome").Which.Url.Should().BeNull();
        }

        [Test]
        public void should_find_links_by_external_id()
        {
            Subject.FindByExternalId("140529").Should().HaveCount(2);
        }

        [Test]
        public void should_find_work_ids_by_isbn()
        {
            var work = Db.Insert(new Work { ForeignWorkId = System.Guid.NewGuid(), Isbn = "9784088725093", Title = "Volume 1" });
            Db.Insert(new Work { ForeignWorkId = System.Guid.NewGuid(), Isbn = "9784088725109", Title = "Volume 2" });

            Subject.FindWorkIdsByIsbn("9784088725093").Should().Equal(work.Id);
        }

        [Test]
        public void should_find_links_by_url()
        {
            Subject.FindByUrl("https://comicvine.gamespot.com/issue/4000-140529/").Should().ContainSingle().Which.WorkId.Should().Be(1);
        }
    }
}
