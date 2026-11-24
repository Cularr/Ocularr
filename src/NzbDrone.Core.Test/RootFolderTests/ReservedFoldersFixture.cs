using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.RootFolders;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.RootFolderTests
{
    [TestFixture]
    public class ReservedFoldersFixture : TestBase
    {
        [TestCase(@".unsorted\Saga 001.cbz", @"C:\Comics\.unsorted\Saga 001.cbz")]
        [TestCase(@".Unsorted\Saga\Saga 001.cbz", @"C:\Comics\.Unsorted\Saga\Saga 001.cbz")]
        public void should_resolve_file_inside_unsorted(string relative, string expected)
        {
            ReservedFolders.ResolveUnsorted(@"C:\Comics".AsOsAgnostic(), relative.AsOsAgnostic()).Should().Be(expected.AsOsAgnostic());
        }

        [TestCase(@"Saga\Saga 001.cbz")]
        [TestCase(@".unsorted\..\Saga\Saga 001.cbz")]
        [TestCase(@".ignore\Saga 001.cbz")]
        [TestCase(@".unsorted")]
        public void should_not_resolve_file_outside_unsorted(string relative)
        {
            ReservedFolders.ResolveUnsorted(@"C:\Comics".AsOsAgnostic(), relative.AsOsAgnostic()).Should().BeNull();
        }
    }
}
