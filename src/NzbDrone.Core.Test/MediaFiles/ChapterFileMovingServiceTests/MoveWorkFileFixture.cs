using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.WorkFileMovingServiceTests
{
    [TestFixture]
    public class MoveWorkFileFixture : CoreTest<WorkFileMovingService>
    {
        private Series _series;
        private WorkFile _workFile;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicContainerInspector();
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\Series\Series".AsOsAgnostic())
                                     .Build();

            _workFile = Builder<WorkFile>.CreateNew()
                                         .With(f => f.Path = null)
                                         .With(f => f.RelativePath = @"Volume 1\File.pdf")
                                         .Build();

            _localWork = Builder<LocalWork>.CreateNew()
                                           .With(l => l.Series = _series)
                                           .With(l => l.Works = Builder<Work>.CreateListOfSize(1).Build().ToList())
                                           .Build();

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(@"C:\Test\Series\Series\Volume 01\File Name.pdf".AsOsAgnostic());

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildVolumePath(It.IsAny<Series>(), It.IsAny<int>(), It.IsAny<List<Work>>()))
                  .Returns(@"C:\Test\Series\Series\Volume 01".AsOsAgnostic());

            var rootFolder = @"C:\Test\Series\".AsOsAgnostic();

            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                .Returns(rootFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(rootFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);
        }

        [Test]
        public void should_catch_UnauthorizedAccessException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<UnauthorizedAccessException>();

            Subject.MoveWorkFile(_workFile, _localWork);
        }

        [Test]
        public void should_catch_InvalidOperationException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<InvalidOperationException>();

            Subject.MoveWorkFile(_workFile, _localWork);
        }

        [Test]
        public void should_notify_on_series_folder_creation()
        {
            Subject.MoveWorkFile(_workFile, _localWork);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ChapterFolderCreatedEvent>(It.Is<ChapterFolderCreatedEvent>(p =>
                      p.SeriesFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_create_the_volume_folder_of_the_built_path()
        {
            _localWork.Works = new List<Work> { new Work { Id = 1, VolumeNumber = 1 }, new Work { Id = 2, VolumeNumber = 0 } };

            Subject.MoveWorkFile(_workFile, _localWork);

            Mocker.GetMock<IBuildFileNames>().Verify(v => v.BuildVolumePath(_series, 1, _localWork.Works), Times.Once());
            Mocker.GetMock<IBuildFileNames>().Verify(v => v.BuildVolumePath(_series, 0, It.IsAny<List<Work>>()), Times.Never());
        }

        [Test]
        public void should_set_last_write_time_of_the_edition_folder()
        {
            _series.VolumeFolder = true;
            _series.EditionFolder = true;

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(@"C:\Test\Series\Series\Edition\Volume 01\File Name.pdf".AsOsAgnostic());

            Subject.MoveWorkFile(_workFile, _localWork);

            Mocker.GetMock<IMediaFileAttributeService>()
                  .Verify(v => v.SetFolderLastWriteTime(@"C:\Test\Series\Series\Edition".AsOsAgnostic(), It.IsAny<DateTime>()), Times.Once());
        }

        [Test]
        public void should_notify_on_volume_folder_creation()
        {
            Subject.MoveWorkFile(_workFile, _localWork);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ChapterFolderCreatedEvent>(It.Is<ChapterFolderCreatedEvent>(p =>
                      p.VolumeFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_not_notify_if_series_folder_already_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_series.Path))
                  .Returns(true);

            Subject.MoveWorkFile(_workFile, _localWork);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ChapterFolderCreatedEvent>(It.Is<ChapterFolderCreatedEvent>(p =>
                      p.SeriesFolder.IsNotNullOrWhiteSpace())),
                      Times.Never());
        }

        [Test]
        public void should_name_file_with_works_of_target_series()
        {
            var magazine = Builder<Series>.CreateNew()
                                          .With(s => s.Id = 2)
                                          .With(s => s.Path = @"C:\Test\Series\Magazine".AsOsAgnostic())
                                          .Build();

            _workFile.Path = @"C:\Test\Series\Series\Volume 1\File.pdf".AsOsAgnostic();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByFileId(_workFile.Id))
                  .Returns(new List<Work> { new Work { Id = 7, SeriesId = 1, VolumeNumber = 3 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(magazine.Id, It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 7 }))))
                  .Returns(new List<Work> { new Work { Id = 7, SeriesId = magazine.Id } });

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), magazine, It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(@"C:\Test\Series\Magazine\File Name.pdf".AsOsAgnostic());

            Subject.MoveWorkFile(_workFile, magazine);

            Mocker.GetMock<IBuildFileNames>()
                  .Verify(v => v.BuildFilePath(It.Is<List<Work>>(w => w.Single().SeriesId == magazine.Id), magazine, _workFile, It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()), Times.Once());
        }

        [Test]
        public void should_detect_comic_folder_from_source_path_when_moving_to_other_series()
        {
            var source = Path.Combine(TempFolder, "Series", "Series c001");
            Directory.CreateDirectory(source);

            var magazine = Builder<Series>.CreateNew()
                                          .With(s => s.Id = 2)
                                          .With(s => s.Path = Path.Combine(TempFolder, "Magazine"))
                                          .Build();

            _workFile.Path = source;
            _workFile.RelativePath = "Series c001";

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByFileId(_workFile.Id))
                  .Returns(new List<Work> { new Work { Id = 7, SeriesId = 1 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(magazine.Id, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new Work { Id = 7, SeriesId = magazine.Id } });

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), magazine, It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Throws(new InvalidOperationException("named"));

            Assert.Throws<InvalidOperationException>(() => Subject.MoveWorkFile(_workFile, magazine));

            Mocker.GetMock<IBuildFileNames>()
                  .Verify(v => v.BuildFilePath(It.IsAny<List<Work>>(), magazine, _workFile, ComicFolder.Extension, It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()), Times.Once());
        }

        private string GivenComicFolder(string source)
        {
            var destination = @"C:\Test\Series\Series\Volume 01\File Name.cbf".AsOsAgnostic();

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(destination);

            Mocker.GetMock<IImportScript>()
                  .Setup(s => s.TryImport(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LocalWork>(), It.IsAny<WorkFile>(), It.IsAny<TransferMode>()))
                  .Returns(ScriptImportDecision.DeferMove);

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(source)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(destination)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(source)).Returns(true);
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(source, true))
                  .Returns(new[] { Path.Combine(source, "001.jpg"), Path.Combine(source, "002.jpg"), Path.Combine(source, "ComicInfo.xml"), Path.Combine(source, "credits.txt") });

            return destination;
        }

        [Test]
        public void should_hardlink_pages_of_comic_folder_individually()
        {
            var source = @"C:\Test\Downloads\Series c001".AsOsAgnostic();
            var destination = GivenComicFolder(source);
            _workFile.Path = source;
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CopyUsingHardlinks).Returns(true);

            Subject.CopyWorkFile(_workFile, _localWork);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.CreateFolder(destination), Times.Once());

            foreach (var name in new[] { "001.jpg", "002.jpg", "ComicInfo.xml" })
            {
                Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(Path.Combine(source, name), Path.Combine(destination, name), TransferMode.HardLinkOrCopy, false), Times.Once());
            }

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(Path.Combine(source, "credits.txt"), It.IsAny<string>(), It.IsAny<TransferMode>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_roll_back_comic_folder_when_transfer_fails()
        {
            var source = @"C:\Test\Downloads\Series c001".AsOsAgnostic();
            var destination = GivenComicFolder(source);
            _workFile.Path = source;

            Mocker.GetMock<IDiskTransferService>()
                  .Setup(s => s.TransferFile(Path.Combine(source, "002.jpg"), It.IsAny<string>(), TransferMode.Move, false))
                  .Throws(new IOException("disk full"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(destination, It.IsAny<bool>()))
                  .Returns(new[] { Path.Combine(destination, "001.jpg"), Path.Combine(destination, "002.jpg") });

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(Path.Combine(source, "001.jpg"))).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(Path.Combine(source, "002.jpg"))).Returns(false);

            Assert.Throws<IOException>(() => Subject.MoveWorkFile(_workFile, _localWork));

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(Path.Combine(destination, "001.jpg"), Path.Combine(source, "001.jpg"), TransferMode.Move, false), Times.Once());
            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(Path.Combine(destination, "002.jpg"), Path.Combine(source, "002.jpg"), TransferMode.Move, false), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(destination, true), Times.Never());
            ExceptionVerification.ExpectedErrors(0);
        }

        [Test]
        public void should_move_whole_comic_folder_when_renaming()
        {
            var source = Path.Combine(_series.Path, "Volume 1", "Series c001");
            var destination = GivenComicFolder(source);
            _workFile.RelativePath = _series.Path.GetRelativePath(source);

            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksByFileId(_workFile.Id)).Returns(_localWork.Works);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(_series.Id, It.IsAny<IEnumerable<int>>())).Returns(_localWork.Works);

            Subject.MoveWorkFile(_workFile, _series);

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFolder(source, destination, TransferMode.Move), Times.Once());
        }

        [Test]
        public void should_not_merge_into_other_comic_folder_differing_only_in_case()
        {
            var source = @"C:\Test\Series\Series\Volume 01\File Name.cbf".AsOsAgnostic();
            GivenComicFolder(source);
            var other = Path.Combine(Path.GetDirectoryName(source), Path.GetFileName(source).ToUpperInvariant());
            _workFile.RelativePath = _series.Path.GetRelativePath(source);

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(other);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(other)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(other)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(Path.GetDirectoryName(other))).Returns(new[] { source, other });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksByFileId(_workFile.Id)).Returns(_localWork.Works);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(_series.Id, It.IsAny<IEnumerable<int>>())).Returns(_localWork.Works);

            Assert.Throws<DestinationAlreadyExistsException>(() => Subject.MoveWorkFile(_workFile, _series));

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFolder(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TransferMode>()), Times.Never());
        }

        [Test]
        public void should_allow_case_only_rename_of_comic_folder()
        {
            var source = @"C:\Test\Series\Series\Volume 01\File Name.cbf".AsOsAgnostic();
            GivenComicFolder(source);
            var renamed = Path.Combine(Path.GetDirectoryName(source), Path.GetFileName(source).ToUpperInvariant());
            _workFile.RelativePath = _series.Path.GetRelativePath(source);

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(renamed);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(renamed)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(renamed)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(Path.GetDirectoryName(renamed))).Returns(new[] { source });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksByFileId(_workFile.Id)).Returns(_localWork.Works);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(_series.Id, It.IsAny<IEnumerable<int>>())).Returns(_localWork.Works);

            Subject.MoveWorkFile(_workFile, _series);

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFolder(source, renamed, TransferMode.Move), Times.Once());
        }

        [Test]
        public void should_keep_subfolders_of_comic_folder_when_importing()
        {
            var source = @"C:\Test\Downloads\Vol 01".AsOsAgnostic();
            var destination = GivenComicFolder(source);
            _workFile.Path = source;

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(source, true))
                  .Returns(new[] { Path.Combine(source, "ComicInfo.xml"), Path.Combine(source, "Chapter 1", "001.jpg") });

            Subject.CopyWorkFile(_workFile, _localWork);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.CreateFolder(Path.Combine(destination, "Chapter 1")), Times.Once());
            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(Path.Combine(source, "Chapter 1", "001.jpg"), Path.Combine(destination, "Chapter 1", "001.jpg"), It.IsAny<TransferMode>(), false), Times.Once());
        }
    }
}
