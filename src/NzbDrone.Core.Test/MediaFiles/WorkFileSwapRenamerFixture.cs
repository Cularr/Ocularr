using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class WorkFileSwapRenamerFixture : CoreTest<WorkFileSwapRenamer>
    {
        private Series _series;
        private WorkFile _english;
        private WorkFile _japanese;
        private string _englishPath;
        private string _japanesePath;
        private string _asideFolder;
        private string _asidePath;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic() };

            var englishVolume = new Work { Id = 1, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            var japaneseVolume = new Work { Id = 2, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };

            _english = new WorkFile { Id = 10, SeriesId = 1, RelativePath = Path.Combine("Japanese", "Series Title v01.cbz"), Works = new List<Work> { englishVolume } };
            _japanese = new WorkFile { Id = 11, SeriesId = 1, RelativePath = Path.Combine("English", "Series Title v01.cbz"), Works = new List<Work> { japaneseVolume } };
            _englishPath = Path.Combine(_series.Path, "Japanese", "Series Title v01.cbz");
            _japanesePath = Path.Combine(_series.Path, "English", "Series Title v01.cbz");
            _asideFolder = Path.Combine(_series.Path, "Japanese", ".swap");
            _asidePath = Path.Combine(_asideFolder, "Series Title v01.cbz");

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(1))
                  .Returns(new List<Work> { englishVolume, japaneseVolume });

            GivenNewPath(_english, _japanesePath);
            GivenNewPath(_japanese, _englishPath);

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(It.IsAny<WorkFile>(), _series))
                  .Callback<WorkFile, Series>((f, s) => f.RelativePath = Path.GetRelativePath(s.Path, f == _english ? _japanesePath : _englishPath))
                  .Returns<WorkFile, Series>((f, s) => f);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_asideFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderEmpty(_asideFolder))
                  .Returns(true);
        }

        private void GivenNewPath(WorkFile workFile, string path)
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), _series, workFile, It.IsAny<string>(), null, null))
                  .Returns(path);
        }

        [Test]
        public void should_swap_paths_of_two_files()
        {
            var asideWhenMoved = string.Empty;

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_english, _series))
                  .Callback<WorkFile, Series>((f, s) =>
                  {
                      asideWhenMoved = f.RelativePath;
                      f.RelativePath = Path.GetRelativePath(s.Path, _japanesePath);
                  })
                  .Returns<WorkFile, Series>((f, s) => f);

            var renamed = Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series);

            renamed.Should().HaveCount(2);
            asideWhenMoved.Should().Be(Path.GetRelativePath(_series.Path, _asidePath));
            _english.RelativePath.Should().Be(Path.Combine("English", "Series Title v01.cbz"));
            _japanese.RelativePath.Should().Be(Path.Combine("Japanese", "Series Title v01.cbz"));

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFile(_englishPath, _asidePath, TransferMode.Move, false), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.CreateFolder(_asideFolder), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(_asideFolder, false), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(_english), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(_japanese), Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<WorkFileRenamedEvent>()), Times.Exactly(2));
        }

        [Test]
        public void should_swap_with_file_at_exact_path_before_file_with_same_stem()
        {
            var digitalVolume = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            var digitalPath = Path.Combine(_series.Path, "English", "Series Title v01.cbr");
            var digital = new WorkFile { Id = 12, SeriesId = 1, RelativePath = Path.Combine("English", "Series Title v01.cbr"), Works = new List<Work> { digitalVolume } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(1))
                  .Returns(new List<Work> { _english.Works.Value[0], _japanese.Works.Value[0], digitalVolume });

            GivenNewPath(digital, digitalPath);

            var renamed = Subject.RenameSwapped(new List<WorkFile> { _english, digital, _japanese }, _series);

            renamed.Should().HaveCount(2);
            Mocker.GetMock<IMoveWorkFiles>().Verify(v => v.MoveWorkFile(digital, _series), Times.Never());
        }

        [Test]
        public void should_move_end_of_chain_before_file_that_needs_its_path()
        {
            var freePath = Path.Combine(_series.Path, "Japanese", "Series Title v01 (Japanese).cbz");
            var order = new List<WorkFile>();
            GivenNewPath(_japanese, freePath);

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(It.IsAny<WorkFile>(), _series))
                  .Callback<WorkFile, Series>((f, s) =>
                  {
                      order.Add(f);
                      f.RelativePath = Path.GetRelativePath(s.Path, f == _english ? _japanesePath : freePath);
                  })
                  .Returns<WorkFile, Series>((f, s) => f);

            var renamed = Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series);

            renamed.Should().HaveCount(2);
            order.Should().Equal(_japanese, _english);
            Mocker.GetMock<IDiskProvider>().Verify(v => v.CreateFolder(It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IDiskTransferService>().Verify(v => v.TransferFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TransferMode>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_restore_both_files_when_last_move_fails()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_english, _series))
                  .Throws(new IOException("disk error"));

            var renamed = Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series);

            renamed.Should().BeEmpty();
            _english.RelativePath.Should().Be(Path.Combine("Japanese", "Series Title v01.cbz"));
            _japanese.RelativePath.Should().Be(Path.Combine("English", "Series Title v01.cbz"));

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFile(_englishPath, _japanesePath, TransferMode.Move, false), Times.Once());
            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFile(_asidePath, _englishPath, TransferMode.Move, false), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(_asideFolder, false), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Never());
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_restore_first_file_when_second_move_fails()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_japanese, _series))
                  .Throws(new IOException("disk error"));

            var renamed = Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series);

            renamed.Should().BeEmpty();
            _english.RelativePath.Should().Be(Path.Combine("Japanese", "Series Title v01.cbz"));
            _japanese.RelativePath.Should().Be(Path.Combine("English", "Series Title v01.cbz"));

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFile(_asidePath, _englishPath, TransferMode.Move, false), Times.Once());
            Mocker.GetMock<IMoveWorkFiles>().Verify(v => v.MoveWorkFile(_english, _series), Times.Never());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Never());
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_keep_aside_folder_when_a_file_is_left_in_it()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_english, _series))
                  .Throws(new IOException("disk error"));

            Mocker.GetMock<IDiskTransferService>()
                  .Setup(s => s.TransferFile(_asidePath, _englishPath, TransferMode.Move, false))
                  .Throws(new IOException("disk error"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderEmpty(_asideFolder))
                  .Returns(false);

            Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series).Should().BeEmpty();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(_asideFolder, It.IsAny<bool>()), Times.Never());
            ExceptionVerification.ExpectedErrors(2);
        }

        [Test]
        public void should_rotate_paths_of_three_files()
        {
            var germanPath = Path.Combine(_series.Path, "German", "Series Title v01.cbz");
            var germanVolume = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            var german = new WorkFile { Id = 12, SeriesId = 1, RelativePath = Path.Combine("German", "Series Title v01.cbz"), Works = new List<Work> { germanVolume } };
            var targets = new Dictionary<WorkFile, string> { { _english, _japanesePath }, { _japanese, germanPath }, { german, _englishPath } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(1))
                  .Returns(new List<Work> { _english.Works.Value[0], _japanese.Works.Value[0], germanVolume });

            GivenNewPath(_japanese, germanPath);
            GivenNewPath(german, _englishPath);

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(It.IsAny<WorkFile>(), _series))
                  .Callback<WorkFile, Series>((f, s) => f.RelativePath = Path.GetRelativePath(s.Path, targets[f]))
                  .Returns<WorkFile, Series>((f, s) => f);

            var renamed = Subject.RenameSwapped(new List<WorkFile> { _english, _japanese, german }, _series);

            renamed.Should().HaveCount(3);
            _english.RelativePath.Should().Be(Path.Combine("English", "Series Title v01.cbz"));
            _japanese.RelativePath.Should().Be(Path.Combine("German", "Series Title v01.cbz"));
            german.RelativePath.Should().Be(Path.Combine("Japanese", "Series Title v01.cbz"));
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<WorkFileRenamedEvent>()), Times.Exactly(3));
        }

        [Test]
        public void should_move_extra_files_of_swapped_files_aside()
        {
            Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series);

            Mocker.GetMock<IParkExtraFiles>()
                  .Verify(v => v.Park(_series, It.Is<List<WorkFile>>(l => l.Count == 2 && l.Contains(_english) && l.Contains(_japanese))), Times.Once());
        }

        [Test]
        public void should_keep_swap_when_aside_folder_cannot_be_deleted()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.DeleteFolder(_asideFolder, false))
                  .Throws(new IOException("access denied"));

            Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series).Should().HaveCount(2);

            _english.RelativePath.Should().Be(Path.Combine("English", "Series Title v01.cbz"));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_skip_file_whose_new_path_cannot_be_built()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), _series, _japanese, It.IsAny<string>(), null, null))
                  .Throws(new NamingFormatException("invalid"));

            Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series).Should().BeEmpty();
        }

        [Test]
        public void should_swap_files_with_different_archive_extensions()
        {
            _japanese.RelativePath = Path.Combine("English", "Series Title v01.cbr");
            GivenNewPath(_japanese, Path.Combine(_series.Path, "Japanese", "Series Title v01.cbr"));

            Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series).Should().HaveCount(2);

            Mocker.GetMock<IParkExtraFiles>()
                  .Verify(v => v.Park(_series, It.Is<List<WorkFile>>(l => l.Count == 2)), Times.Once());
        }

        [Test]
        public void should_leave_files_without_swap_to_rename_loop()
        {
            GivenNewPath(_english, Path.Combine(_series.Path, "English", "Series Title v02.cbz"));
            GivenNewPath(_japanese, Path.Combine(_series.Path, "Japanese", "Series Title v02.cbz"));

            var renamed = Subject.RenameSwapped(new List<WorkFile> { _english, _japanese }, _series);

            renamed.Should().BeEmpty();
            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TransferMode>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IMoveWorkFiles>().Verify(v => v.MoveWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>()), Times.Never());
        }
    }
}
