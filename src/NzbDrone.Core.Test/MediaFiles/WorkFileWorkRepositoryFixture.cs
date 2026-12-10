using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class WorkFileWorkRepositoryFixture : DbTest<WorkFileWorkRepository, WorkFileWork>
    {
        [Test]
        public void should_replace_links_in_one_go()
        {
            var first = Subject.Insert(new WorkFileWork { WorkFileId = 100, WorkId = 1 });
            var second = Subject.Insert(new WorkFileWork { WorkFileId = 200, WorkId = 2 });

            Subject.ReplaceLinks(new List<WorkFileWork> { first, second },
                                 new List<WorkFileWork> { new() { WorkFileId = 100, WorkId = 2 }, new() { WorkFileId = 200, WorkId = 1 } });

            Subject.All().Select(l => $"{l.WorkFileId}:{l.WorkId}").Should().BeEquivalentTo("100:2", "200:1");
        }

        [Test]
        public void should_find_links_by_work_ids()
        {
            Subject.Insert(new WorkFileWork { WorkFileId = 100, WorkId = 1 });
            Subject.Insert(new WorkFileWork { WorkFileId = 200, WorkId = 2 });

            Subject.GetByWorkIds(new List<int> { 2 }).Single().WorkFileId.Should().Be(200);
        }
    }
}
