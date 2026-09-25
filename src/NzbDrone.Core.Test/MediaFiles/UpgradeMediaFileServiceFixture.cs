using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class UpgradeMediaFileServiceFixture : CoreTest<UpgradeMediaFileService>
    {
        private ChapterFile _chapterFile;
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _localChapter = new LocalChapter();
            _localChapter.Series = new Series
                                   {
                                       Path = @"C:\Test\TV\Series".AsOsAgnostic()
                                   };

            _chapterFile = Builder<ChapterFile>
                .CreateNew()
                .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localChapter.Series.Path).FullName))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.GetParentFolder(It.IsAny<string>()))
                  .Returns<string>(c => Path.GetDirectoryName(c));
        }

        private void GivenSingleChapterWithSingleChapterFile()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new ChapterFile
                                                                                {
                                                                                    Id = 1,
                                                                                    RelativePath = @"Volume 01\30.rock.s01e01.avi",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        private void GivenMultipleChaptersWithSingleChapterFile()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new ChapterFile
                                                                                {
                                                                                    Id = 1,
                                                                                    RelativePath = @"Volume 01\30.rock.s01e01.avi",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        private void GivenMultipleChaptersWithMultipleChapterFiles()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .TheFirst(1)
                                                     .With(e => e.ChapterFile = new ChapterFile
                                                                                {
                                                                                    Id = 1,
                                                                                    RelativePath = @"Volume 01\30.rock.s01e01.avi",
                                                                                })
                                                     .TheNext(1)
                                                     .With(e => e.ChapterFile = new ChapterFile
                                                                                {
                                                                                    Id = 2,
                                                                                    RelativePath = @"Volume 01\30.rock.s01e02.avi",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        [Test]
        public void should_delete_single_chapter_file_once()
        {
            GivenSingleChapterWithSingleChapterFile();

            Subject.UpgradeChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_the_same_chapter_file_only_once()
        {
            GivenMultipleChaptersWithSingleChapterFile();

            Subject.UpgradeChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_multiple_different_chapter_files()
        {
            GivenMultipleChaptersWithMultipleChapterFiles();

            Subject.UpgradeChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_delete_chapter_file_from_database()
        {
            GivenSingleChapterWithSingleChapterFile();

            Subject.UpgradeChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<ChapterFile>(), DeleteMediaFileReason.Upgrade), Times.Once());
        }

        [Test]
        public void should_delete_existing_file_fromdb_if_file_doesnt_exist()
        {
            GivenSingleChapterWithSingleChapterFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localChapter.Chapters.Single().ChapterFile, DeleteMediaFileReason.Upgrade), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_try_to_recyclebin_existing_file_if_file_doesnt_exist()
        {
            GivenSingleChapterWithSingleChapterFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_return_old_chapter_file_in_oldFiles()
        {
            GivenSingleChapterWithSingleChapterFile();

            Subject.UpgradeChapterFile(_chapterFile, _localChapter).OldFiles.Count.Should().Be(1);
        }

        [Test]
        public void should_return_old_chapter_files_in_oldFiles()
        {
            GivenMultipleChaptersWithMultipleChapterFiles();

            Subject.UpgradeChapterFile(_chapterFile, _localChapter).OldFiles.Count.Should().Be(2);
        }

        [Test]
        public void should_throw_if_there_are_existing_chapter_files_and_the_root_folder_is_missing()
        {
            GivenSingleChapterWithSingleChapterFile();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localChapter.Series.Path).FullName))
                  .Returns(false);

            Assert.Throws<RootFolderNotFoundException>(() => Subject.UpgradeChapterFile(_chapterFile, _localChapter));

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localChapter.Chapters.Single().ChapterFile, DeleteMediaFileReason.Upgrade), Times.Never());
        }

        [Test]
        public void should_import_if_existing_file_doesnt_exist_in_db()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(null))
                                                     .Build()
                                                     .ToList();

            Subject.UpgradeChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localChapter.Chapters.Single().ChapterFile, It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }
    }
}
