using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class MediaFileTableCleanupServiceFixture : CoreTest<MediaFileTableCleanupService>
    {
        private const string DELETED_PATH = "ANY FILE WITH THIS PATH IS CONSIDERED DELETED!";
        private List<Chapter> _chapters;
        private Series _series;

        [SetUp]
        public void SetUp()
        {
            _chapters = Builder<Chapter>.CreateListOfSize(10)
                  .Build()
                  .ToList();

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\Series\Series".AsOsAgnostic())
                                     .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(e => e.FileExists(It.Is<string>(c => !c.Contains(DELETED_PATH))))
                  .Returns(true);

            Mocker.GetMock<IChapterService>()
                  .Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                  .Returns(_chapters);
        }

        private void GivenChapterFiles(IEnumerable<ChapterFile> chapterFiles)
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(c => c.GetFilesBySeries(It.IsAny<int>()))
                  .Returns(chapterFiles.ToList());
        }

        private void GivenFilesAreNotAttachedToChapter()
        {
            _chapters.ForEach(e => e.ChapterFileId = 0);

            Mocker.GetMock<IChapterService>()
                  .Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                  .Returns(_chapters);
        }

        private List<string> FilesOnDisk(IEnumerable<ChapterFile> chapterFiles)
        {
            return chapterFiles.Select(e => Path.Combine(_series.Path, e.RelativePath)).ToList();
        }

        [Test]
        public void should_skip_files_that_exist_in_disk()
        {
            var chapterFiles = Builder<ChapterFile>.CreateListOfSize(10)
                .Build();

            GivenChapterFiles(chapterFiles);

            Subject.Clean(_series, FilesOnDisk(chapterFiles));

            Mocker.GetMock<IChapterService>().Verify(c => c.UpdateChapter(It.IsAny<Chapter>()), Times.Never());
        }

        [Test]
        public void should_delete_non_existent_files()
        {
            var chapterFiles = Builder<ChapterFile>.CreateListOfSize(10)
                .Random(2)
                .With(c => c.RelativePath = DELETED_PATH)
                .Build();

            GivenChapterFiles(chapterFiles);

            Subject.Clean(_series, FilesOnDisk(chapterFiles.Where(e => e.RelativePath != DELETED_PATH)));

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.Is<ChapterFile>(e => e.RelativePath == DELETED_PATH), DeleteMediaFileReason.MissingFromDisk), Times.Exactly(2));
        }

        [Test]
        public void should_delete_files_that_dont_belong_to_any_chapters()
        {
            var chapterFiles = Builder<ChapterFile>.CreateListOfSize(10)
                                .Random(10)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenChapterFiles(chapterFiles);
            GivenFilesAreNotAttachedToChapter();

            Subject.Clean(_series, FilesOnDisk(chapterFiles));

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.IsAny<ChapterFile>(), DeleteMediaFileReason.NoLinkedChapters), Times.Exactly(10));
        }

        [Test]
        public void should_unlink_chapter_when_chapterFile_does_not_exist()
        {
            GivenChapterFiles(new List<ChapterFile>());

            Subject.Clean(_series, new List<string>());

            Mocker.GetMock<IChapterService>().Verify(c => c.UpdateChapter(It.Is<Chapter>(e => e.ChapterFileId == 0)), Times.Exactly(10));
        }

        [Test]
        public void should_not_update_chapter_when_chapterFile_exists()
        {
            var chapterFiles = Builder<ChapterFile>.CreateListOfSize(10)
                                .Random(10)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenChapterFiles(chapterFiles);

            Subject.Clean(_series, FilesOnDisk(chapterFiles));

            Mocker.GetMock<IChapterService>().Verify(c => c.UpdateChapter(It.IsAny<Chapter>()), Times.Never());
        }
    }
}
