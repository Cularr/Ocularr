using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.RootFolderTests
{
    [TestFixture]
    public class RootFolderRepositoryFixture : DbTest<RootFolderRepository, RootFolder>
    {
        [Test]
        public void should_store_add_defaults()
        {
            var rootFolder = new RootFolder
            {
                Path = "/comics",
                DefaultQualityProfileId = 3,
                DefaultMonitorOption = MonitorTypes.Future,
                DefaultNewItemMonitorOption = NewItemMonitorTypes.None,
                DefaultTags = new HashSet<int> { 1, 4 }
            };

            Subject.Insert(rootFolder);

            var stored = Subject.Get(rootFolder.Id);

            stored.DefaultQualityProfileId.Should().Be(3);
            stored.DefaultMonitorOption.Should().Be(MonitorTypes.Future);
            stored.DefaultNewItemMonitorOption.Should().Be(NewItemMonitorTypes.None);
            stored.DefaultTags.Should().BeEquivalentTo(new[] { 1, 4 });
        }

        [Test]
        public void should_default_to_no_add_defaults()
        {
            var rootFolder = new RootFolder { Path = "/comics" };

            Subject.Insert(rootFolder);

            var stored = Subject.Get(rootFolder.Id);

            stored.DefaultQualityProfileId.Should().Be(0);
            stored.DefaultTags.Should().BeEmpty();
        }
    }
}
