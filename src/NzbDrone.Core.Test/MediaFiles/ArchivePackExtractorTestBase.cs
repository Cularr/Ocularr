using System.IO;
using System.IO.Compression;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public abstract class ArchivePackExtractorTestBase : CoreTest<ArchivePackExtractor>
    {
        protected string _downloads;
        protected string _temp;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicContainerInspector();
            _downloads = Path.Combine(TempFolder, "downloads");
            _temp = Path.Combine(TempFolder, "app", "temp");
            Directory.CreateDirectory(_downloads);
            Directory.CreateDirectory(_temp);

            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.TempFolder).Returns(_temp);

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(s => s.CreateFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(s => s.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(s => s.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>())).Callback<string, bool>(Directory.Delete);
            disk.Setup(s => s.GetAvailableSpace(It.IsAny<string>())).Returns((long?)null);
            disk.Setup(s => s.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            disk.Setup(s => s.EnsureFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(s => s.GetFileSize(It.IsAny<string>())).Returns<string>(p => new FileInfo(p).Length);
        }

        protected string DownloadPath(string name) => Path.Combine(_downloads, name);

        protected string GivenPack(params string[] names)
        {
            return TestArchives.CreateZip(DownloadPath("pack.zip"), CompressionLevel.NoCompression, names.Select(n => (n, TestArchives.Cbz(n))).ToArray());
        }

        protected void AssertFailedCleanly(ArchivePackExtraction extraction)
        {
            ExceptionVerification.ExpectedWarns(1);
            extraction.Success.Should().BeFalse();
            extraction.Error.Should().NotBeNullOrWhiteSpace();
            extraction.Files.Should().BeEmpty();
            Directory.Exists(extraction.StagingFolder).Should().BeFalse();
            Directory.GetFiles(TempFolder, "evil*", SearchOption.AllDirectories).Should().BeEmpty();
        }
    }
}
