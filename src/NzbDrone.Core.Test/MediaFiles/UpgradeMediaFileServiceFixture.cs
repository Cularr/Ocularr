using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class UpgradeMediaFileServiceFixture : CoreTest<UpgradeMediaFileService>
    {
        private WorkFile _workFile;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _localWork = new LocalWork();
            _localWork.Series = new Series
            {
                Path = @"C:\Test\Series\Series".AsOsAgnostic()
            };

            _workFile = Builder<WorkFile>
                .CreateNew()
                .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localWork.Series.Path).FullName))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.GetParentFolder(It.IsAny<string>()))
                  .Returns<string>(c => Path.GetDirectoryName(c));
        }

        private void GivenSingleChapterWithSingleWorkFile()
        {
            _localWork.Works = Builder<Work>.CreateListOfSize(1)
                                            .All()
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>
                                            {
                                                new WorkFile
                                                {
                                                    Id = 1,
                                                    RelativePath = @"Volume 01\30.rock.v01c01.pdf",
                                                }
                                            })
                                            .Build()
                                            .ToList();
        }

        private void GivenMultipleChaptersWithSingleWorkFile()
        {
            _localWork.Works = Builder<Work>.CreateListOfSize(2)
                                            .All()
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>
                                            {
                                                new WorkFile
                                                {
                                                    Id = 1,
                                                    RelativePath = @"Volume 01\30.rock.v01c01.pdf",
                                                }
                                            })
                                            .Build()
                                            .ToList();
        }

        private void GivenMultipleChaptersWithMultipleWorkFiles()
        {
            _localWork.Works = Builder<Work>.CreateListOfSize(2)
                                            .TheFirst(1)
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>
                                            {
                                                new WorkFile
                                                {
                                                    Id = 1,
                                                    RelativePath = @"Volume 01\30.rock.v01c01.pdf",
                                                }
                                            })
                                            .TheNext(1)
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>
                                            {
                                                new WorkFile
                                                {
                                                    Id = 2,
                                                    RelativePath = @"Volume 01\30.rock.s01e02.avi",
                                                }
                                            })
                                            .Build()
                                            .ToList();
        }

        [Test]
        public void should_delete_single_chapter_file_once()
        {
            GivenSingleChapterWithSingleWorkFile();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_the_same_chapter_file_only_once()
        {
            GivenMultipleChaptersWithSingleWorkFile();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_multiple_different_chapter_files()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_delete_chapter_file_from_database()
        {
            GivenSingleChapterWithSingleWorkFile();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<WorkFile>(), DeleteMediaFileReason.Upgrade), Times.Once());
        }

        [Test]
        public void should_delete_existing_file_fromdb_if_file_doesnt_exist()
        {
            GivenSingleChapterWithSingleWorkFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localWork.Works.Single().WorkFiles.Value.Single(), DeleteMediaFileReason.Upgrade), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_try_to_recyclebin_existing_file_if_file_doesnt_exist()
        {
            GivenSingleChapterWithSingleWorkFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_return_old_chapter_file_in_oldFiles()
        {
            GivenSingleChapterWithSingleWorkFile();

            Subject.UpgradeWorkFile(_workFile, _localWork).OldFiles.Count.Should().Be(1);
        }

        [Test]
        public void should_return_old_chapter_files_in_oldFiles()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();

            Subject.UpgradeWorkFile(_workFile, _localWork).OldFiles.Count.Should().Be(2);
        }

        [Test]
        public void should_throw_if_there_are_existing_chapter_files_and_the_root_folder_is_missing()
        {
            GivenSingleChapterWithSingleWorkFile();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localWork.Series.Path).FullName))
                  .Returns(false);

            Assert.Throws<RootFolderNotFoundException>(() => Subject.UpgradeWorkFile(_workFile, _localWork));

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localWork.Works.Single().WorkFiles.Value.Single(), DeleteMediaFileReason.Upgrade), Times.Never());
        }

        [Test]
        public void should_import_if_existing_file_doesnt_exist_in_db()
        {
            _localWork.Works = Builder<Work>.CreateListOfSize(1)
                                            .All()
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>())
                                            .Build()
                                            .ToList();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<WorkFile>(), It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }
    }
}
