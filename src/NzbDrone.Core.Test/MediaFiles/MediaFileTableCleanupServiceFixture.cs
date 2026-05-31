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
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class MediaFileTableCleanupServiceFixture : CoreTest<MediaFileTableCleanupService>
    {
        private const string DELETED_PATH = "ANY FILE WITH THIS PATH IS CONSIDERED DELETED!";
        private Series _series;

        [SetUp]
        public void SetUp()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\Series\Series".AsOsAgnostic())
                                     .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(e => e.FileExists(It.Is<string>(c => !c.Contains(DELETED_PATH))))
                  .Returns(true);
        }

        private void GivenWorkFiles(IEnumerable<WorkFile> workFiles)
        {
            foreach (var workFile in workFiles)
            {
                workFile.Works = new List<Work> { new Work { Id = workFile.Id } };
            }

            Mocker.GetMock<IMediaFileService>()
                  .Setup(c => c.GetFilesBySeries(It.IsAny<int>()))
                  .Returns(workFiles.ToList());
        }

        private void GivenFilesAreNotAttachedToWorks(IEnumerable<WorkFile> workFiles)
        {
            foreach (var workFile in workFiles)
            {
                workFile.Works = new List<Work>();
            }
        }

        private List<string> FilesOnDisk(IEnumerable<WorkFile> workFiles)
        {
            return workFiles.Select(e => Path.Combine(_series.Path, e.RelativePath)).ToList();
        }

        [Test]
        public void should_skip_files_that_exist_in_disk()
        {
            var workFiles = Builder<WorkFile>.CreateListOfSize(10)
                .Build();

            GivenWorkFiles(workFiles);

            Subject.Clean(_series, FilesOnDisk(workFiles));

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.IsAny<WorkFile>(), It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }

        [Test]
        public void should_delete_non_existent_files()
        {
            var workFiles = Builder<WorkFile>.CreateListOfSize(10)
                .Random(2)
                .With(c => c.RelativePath = DELETED_PATH)
                .Build();

            GivenWorkFiles(workFiles);

            Subject.Clean(_series, FilesOnDisk(workFiles.Where(e => e.RelativePath != DELETED_PATH)));

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.Is<WorkFile>(e => e.RelativePath == DELETED_PATH), DeleteMediaFileReason.MissingFromDisk), Times.Exactly(2));
        }

        [Test]
        public void should_delete_files_that_dont_belong_to_any_works()
        {
            var workFiles = Builder<WorkFile>.CreateListOfSize(10)
                                .Random(10)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenWorkFiles(workFiles);
            GivenFilesAreNotAttachedToWorks(workFiles);

            Subject.Clean(_series, FilesOnDisk(workFiles));

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.IsAny<WorkFile>(), DeleteMediaFileReason.NoLinkedChapters), Times.Exactly(10));
        }
    }
}
