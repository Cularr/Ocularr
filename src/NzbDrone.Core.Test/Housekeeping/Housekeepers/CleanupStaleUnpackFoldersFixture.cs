using System;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupStaleUnpackFoldersFixture : CoreTest<CleanupStaleUnpackFolders>
    {
        private string _root;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.TempFolder).Returns("/tmp/ocularr");
            _root = Path.Combine("/tmp/ocularr", "ocularr_unpack");

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_root)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new[] { "/old", "/new" });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderGetLastWrite("/old")).Returns(DateTime.UtcNow.AddDays(-2));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderGetLastWrite("/new")).Returns(DateTime.UtcNow.AddMinutes(-5));
        }

        [Test]
        public void should_delete_only_stale_staging_folders()
        {
            Subject.Clean();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder("/old", true), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder("/new", It.IsAny<bool>()), Times.Never());
        }
    }
}
