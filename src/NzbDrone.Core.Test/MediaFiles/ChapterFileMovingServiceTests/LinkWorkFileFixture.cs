using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.WorkFileMovingServiceTests
{
    [TestFixture]
    public class LinkWorkFileFixture : CoreTest<WorkFileMovingService>
    {
        private const string Root = @"C:\Test\Comics\";

        private Series _magazine;
        private WorkFile _workFile;
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            _magazine = new Series { Id = 2, Path = @"C:\Test\Comics\Weekly Series Title Magazine".AsOsAgnostic() };
            _workFile = new WorkFile { SeriesId = 2, Path = @"C:\Test\Comics\Series Title\Series Title - c823.cbz".AsOsAgnostic() };
            _works = new List<Work> { new() { Id = 823, SeriesId = 2, Kind = WorkKind.Chapter } };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(@"C:\Test\Comics\Weekly Series Title Magazine\WCM - Series Title 823.cbz".AsOsAgnostic());

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildVolumePath(It.IsAny<Series>(), It.IsAny<int>(), It.IsAny<List<Work>>()))
                  .Returns(_magazine.Path);

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                  .Returns(Root.AsOsAgnostic());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(Root.AsOsAgnostic()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_workFile.Path))
                  .Returns(true);
        }

        [Test]
        public void should_link_into_the_target_series()
        {
            Subject.LinkWorkFile(_workFile, _magazine, _works, TransferMode.HardLink);

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFile(_workFile.Path, @"C:\Test\Comics\Weekly Series Title Magazine\WCM - Series Title 823.cbz".AsOsAgnostic(), TransferMode.HardLink, false), Times.Once());

            _workFile.RelativePath.Should().Be("WCM - Series Title 823.cbz");
        }

        [Test]
        public void should_not_link_when_the_root_folder_is_missing()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(Root.AsOsAgnostic()))
                  .Returns(false);

            Assert.Throws<RootFolderNotFoundException>(() => Subject.LinkWorkFile(_workFile, _magazine, _works, TransferMode.HardLink));

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TransferMode>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_remove_a_partly_linked_comic_folder()
        {
            var source = @"C:\Test\Comics\Series Title\Series Title - c823".AsOsAgnostic();
            var destination = @"C:\Test\Comics\Weekly Series Title Magazine\WCM - Series Title 823".AsOsAgnostic();
            var page = System.IO.Path.Combine(source, "001.jpg");
            _workFile.Path = source;

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(destination);

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(source)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(source, true)).Returns(new[] { page });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(destination, true)).Returns(System.Array.Empty<string>());

            Mocker.GetMock<IDiskTransferService>()
                  .Setup(s => s.TransferFile(page, It.IsAny<string>(), TransferMode.HardLink, false))
                  .Throws(new System.IO.IOException("Invalid cross-device link"));

            Assert.Throws<System.IO.IOException>(() => Subject.LinkWorkFile(_workFile, _magazine, _works, TransferMode.HardLink));

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(destination, true), Times.Once());
        }
    }
}
