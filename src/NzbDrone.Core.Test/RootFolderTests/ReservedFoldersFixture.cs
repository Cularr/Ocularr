using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.RootFolders;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.RootFolderTests
{
    [TestFixture]
    public class ReservedFoldersFixture : TestBase
    {
        [TestCase(@".unsorted\Series Title 001.cbz", @"C:\Comics\.unsorted\Series Title 001.cbz")]
        [TestCase(@".Unsorted\Series Title\Series Title 001.cbz", @"C:\Comics\.Unsorted\Series Title\Series Title 001.cbz")]
        public void should_resolve_file_inside_unsorted(string relative, string expected)
        {
            ReservedFolders.ResolveUnsorted(@"C:\Comics".AsOsAgnostic(), relative.AsOsAgnostic()).Should().Be(expected.AsOsAgnostic());
        }

        [TestCase(@"Series Title\Series Title 001.cbz")]
        [TestCase(@".unsorted\..\Series Title\Series Title 001.cbz")]
        [TestCase(@".ignore\Series Title 001.cbz")]
        [TestCase(@".unsorted")]
        public void should_not_resolve_file_outside_unsorted(string relative)
        {
            ReservedFolders.ResolveUnsorted(@"C:\Comics".AsOsAgnostic(), relative.AsOsAgnostic()).Should().BeNull();
        }
    }
}
