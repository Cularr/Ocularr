using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class LinkedWorkFileServiceFixture : CoreTest<LinkedWorkFileService>
    {
        private Series _magazine;
        private WorkFile _source;
        private WorkFile _copy;
        private List<WorkFile> _files;
        private string _sourcePath;
        private string _copyPath;

        [SetUp]
        public void Setup()
        {
            _magazine = new Series { Id = 2, Path = @"C:\Test\Weekly Series Title Magazine".AsOsAgnostic() };
            _source = GivenFile(10, 1, "Series Title - c823.cbr");
            _copy = GivenFile(11, 2, "Series Title Magazine - Series Title 823.cbr");
            _files = new List<WorkFile> { _source, _copy };
            _sourcePath = Path.Combine(@"C:\Test\Series Title".AsOsAgnostic(), _source.RelativePath);
            _copyPath = Path.Combine(_magazine.Path, _copy.RelativePath);

            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.HardLink);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _files.Where(f => f.Works.Value.Any(w => ids.Contains(w.Id))).ToList());

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Returns(_magazine);
        }

        private static WorkFile GivenFile(int id, int seriesId, string relativePath)
        {
            return new WorkFile
            {
                Id = id,
                SeriesId = seriesId,
                RelativePath = relativePath,
                Size = 1000,
                Quality = new QualityModel(Quality.RetailLQ),
                ReleaseGroup = "Group",
                SceneName = "Series.Title.823",
                OriginalFilePath = "Series.Title.823/Series Title 823.cbr",
                Works = new List<Work> { new() { Id = 823 } }
            };
        }

        [Test]
        public void should_find_copy_with_same_works_and_release()
        {
            Subject.FindCopies(_source).Should().ContainSingle().Which.Should().BeSameAs(_copy);
        }

        [Test]
        public void should_not_find_file_of_other_size()
        {
            _copy.Size = 999;

            Subject.FindCopies(_source).Should().BeEmpty();
        }

        [Test]
        public void should_not_find_copies_of_unsaved_file()
        {
            _source.Id = 0;

            Subject.FindCopies(_source).Should().BeEmpty();
        }

        private static bool IsPartial(string path, string target)
        {
            return Path.GetDirectoryName(path) == Path.GetDirectoryName(target) &&
                   path.EndsWith(".partial") &&
                   Path.GetFileName(path).Length <= LongPathSupport.MaxFileNameLength &&
                   Path.GetFileName(target).StartsWith(Path.GetFileName(path).Substring(0, 10));
        }

        [Test]
        public void should_relink_through_partial_file()
        {
            _source.Size = 1200;
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_copyPath)).Returns(true);

            Subject.Relink(_source, _sourcePath, _copy).Should().BeTrue();

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(_sourcePath, It.Is<string>(p => IsPartial(p, _copyPath)), TransferMode.HardLink, true), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(It.Is<string>(p => IsPartial(p, _copyPath)), _copyPath, It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.Is<WorkFile>(f => f.Id == 11 && f.Size == 1200)), Times.Once());
        }

        [Test]
        public void should_keep_partial_name_within_file_name_limit()
        {
            _copy.RelativePath = new string('a', 250) + ".cbr";
            _copyPath = Path.Combine(_magazine.Path, _copy.RelativePath);

            Subject.Relink(_source, _sourcePath, _copy).Should().BeTrue();

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(_sourcePath, It.Is<string>(p => IsPartial(p, _copyPath)), TransferMode.HardLink, true), Times.Once());
        }

        [Test]
        public void should_keep_copy_when_link_fails()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.HardLinkOrCopy);
            Mocker.GetMock<IDiskTransferService>()
                  .Setup(s => s.TransferFile(_sourcePath, It.IsAny<string>(), TransferMode.HardLinkOrCopy, true))
                  .Throws(new IOException("disk full"));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.Is<string>(p => p.EndsWith(".partial")))).Returns(true);

            Subject.Relink(_source, _sourcePath, _copy).Should().BeFalse();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.Is<string>(p => IsPartial(p, _copyPath))), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_restore_copy_when_replacing_it_fails()
        {
            var moves = 0;
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_copyPath)).Returns(true);
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.MoveFile(It.Is<string>(p => p.EndsWith(".partial")), _copyPath, It.IsAny<bool>()))
                  .Callback(() =>
                  {
                      if (moves++ == 0)
                      {
                          throw new IOException("disk full");
                      }
                  });

            Subject.Relink(_source, _sourcePath, _copy).Should().BeFalse();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(_copyPath), Times.Never());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(It.Is<string>(p => IsPartial(p, _copyPath)), _copyPath, It.IsAny<bool>()), Times.Exactly(2));
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_skip_copy_of_deleted_series()
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Throws(new ModelNotFoundException(typeof(Series), 2));

            Subject.Relink(_source, _sourcePath, _copy).Should().BeFalse();

            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TransferMode>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_keep_old_copy_when_it_cannot_be_removed()
        {
            var newPath = Path.ChangeExtension(_copyPath, ".cbz");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.DeleteFile(_copyPath)).Throws(new IOException("in use"));

            Subject.Relink(_source, _sourcePath, _copy, ".cbz").Should().BeFalse();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(newPath), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_replace_linked_folder_with_extra_files()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_copyPath)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(_copyPath, true)).Returns(new[] { Path.Combine(_copyPath, "001.jpg"), Path.Combine(_copyPath, "notes.txt") });

            Subject.Relink(_source, _sourcePath, _copy, ".cbz").Should().BeFalse();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TransferMode>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_follow_new_extension()
        {
            var newPath = Path.ChangeExtension(_copyPath, ".cbz");

            Subject.Relink(_source, _sourcePath, _copy, ".cbz").Should().BeTrue();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(It.Is<string>(p => IsPartial(p, newPath)), newPath, It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(_copyPath), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.Is<WorkFile>(f => f.Id == 11 && f.RelativePath == "Series Title Magazine - Series Title 823.cbz")), Times.Once());
            Mocker.GetMock<NzbDrone.Core.Messaging.Events.IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkFileRenamedEvent>(e => e.Series == _magazine && e.OriginalPath == _copyPath)), Times.Once());
        }

        [Test]
        public void should_keep_detected_language_on_relinked_copy()
        {
            _source.LanguageDetected = true;
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_copyPath)).Returns(true);

            Subject.Relink(_source, _sourcePath, _copy).Should().BeTrue();

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.Is<WorkFile>(f => f.Id == 11 && f.LanguageDetected)), Times.Once());
        }
    }
}
