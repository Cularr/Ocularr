using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.DiskScanServiceTests
{
    [TestFixture]
    public class FilterPathsFixture : CoreTest<DiskScanService>
    {
        private readonly string _downloads = @"C:\Downloads".AsOsAgnostic();

        [Test]
        public void should_filter_comic_folder_named_ignore()
        {
            var ignored = @"C:\Downloads\.ignore".AsOsAgnostic();
            var kept = @"C:\Downloads\Series Title 001.cbz".AsOsAgnostic();

            Subject.FilterPaths(_downloads, new[] { ignored, kept }).Should().Equal(kept);
        }

        [Test]
        public void should_filter_files_when_scanning_inside_ignore()
        {
            var ignore = @"C:\Downloads\.ignore".AsOsAgnostic();

            Subject.FilterPaths(ignore, new[] { @"C:\Downloads\.ignore\Series Title 001.cbz".AsOsAgnostic() }).Should().BeEmpty();
        }
    }
}
