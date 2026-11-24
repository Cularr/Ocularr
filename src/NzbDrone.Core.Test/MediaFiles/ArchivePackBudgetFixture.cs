using System.IO;
using System.IO.Compression;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ArchivePackBudgetFixture : ArchivePackExtractorTestBase
    {
        [Test]
        public void should_reject_pack_that_expands_far_beyond_its_size()
        {
            var path = TestArchives.CreateZip(DownloadPath("pack.zip"), CompressionLevel.SmallestSize, ("evil1.cbz", new byte[16 * 1024 * 1024]), ("evil2.cbz", new byte[16 * 1024 * 1024]));

            new FileInfo(path).Length.Should().BeLessThan(1024 * 1024);
            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_keep_minimum_free_space_for_imports_when_unpacking()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.MinimumFreeSpaceWhenImporting).Returns(200);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetAvailableSpace(It.IsAny<string>())).Returns(150L * 1024 * 1024);

            AssertFailedCleanly(Subject.Extract(GivenPack("evil.cbz")));
        }
    }
}
