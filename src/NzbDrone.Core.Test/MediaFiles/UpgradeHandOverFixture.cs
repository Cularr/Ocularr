using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UpgradeHandOverFixture : CoreTest<UpgradeMediaFileService>
    {
        private Series _series;
        private Series _magazine;
        private Work _chapter;
        private WorkFile _chapterFile;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(It.IsAny<WorkFile>()))
                  .Returns(new List<WorkFile>());

            _series = new Series { Id = 1, Path = @"C:\Test\Manga\Series Title".AsOsAgnostic(), QualityProfile = new QualityProfile { PartialUpgradeAllowed = true } };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Manga\Weekly Series Title Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine };
            _chapter = new Work { Id = 823, SeriesId = 1, Kind = WorkKind.Chapter, FileState = WorkFileState.Direct };
            _chapterFile = new WorkFile { Id = 5, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Works = new List<Work> { _chapter } };
            _chapter.WorkFiles = new List<WorkFile> { _chapterFile };

            _localWork = new LocalWork { Series = _series, Works = new List<Work> { new Work { Id = 84, SeriesId = 1, Kind = WorkKind.Volume } } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(new WorkCoverage { Files = new List<WorkFile> { _chapterFile } });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(_series, It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 823 })), null))
                  .Returns(new List<Series> { _magazine });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.Move(_series, _magazine, _chapterFile, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()))
                  .Returns(new RenamedWorkFile { WorkFile = _chapterFile });

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.GetParentFolder(It.IsAny<string>())).Returns<string>(c => Path.GetDirectoryName(c));
        }

        private void VerifyHandedOver()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, _chapterFile, It.Is<List<int>>(ids => ids.Single() == 823), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Once());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(_chapterFile, It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }

        private void VerifyReplaced()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(_chapterFile, DeleteMediaFileReason.Upgrade), Times.Once());
        }

        [Test]
        public void should_hand_a_covered_chapter_file_to_the_magazine()
        {
            var result = Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            VerifyHandedOver();
            result.OldFiles.Should().BeEmpty();
        }

        [Test]
        public void should_set_a_covered_chapter_file_aside_before_importing()
        {
            var path = Path.Combine(_series.Path, "Series Title - c823.cbz");
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(path)).Returns(false);

            Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.MoveFile(path, It.Is<string>(b => b.Contains(".ocularr-upgrade-")), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(_series, _magazine, _chapterFile, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.Is<string>(b => b.Contains(".ocularr-upgrade-"))), Times.Once());
        }

        [Test]
        public void should_only_drop_the_record_of_a_missing_hand_over_candidate()
        {
            var path = Path.Combine(_series.Path, "Series Title - c823.cbz");
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(path)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(path)).Returns(false);

            Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Verify(v => v.Move(It.IsAny<Series>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(_chapterFile, DeleteMediaFileReason.Upgrade), Times.Once());
        }

        [Test]
        public void should_replace_the_same_chapter_on_upgrade()
        {
            _localWork.Works = new List<Work> { _chapter };

            Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            VerifyReplaced();
        }

        [Test]
        public void should_replace_when_the_magazine_holds_its_own_file()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.HoldsFile(It.IsAny<List<Series>>(), It.IsAny<List<int>>(), It.IsAny<WorkFile>()))
                  .Returns(true);

            Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            VerifyReplaced();
        }

        [Test]
        public void should_replace_when_no_other_series_links_the_chapter()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(_series, It.IsAny<List<int>>(), null))
                  .Returns(new List<Series>());

            Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            VerifyReplaced();
        }

        [Test]
        public void should_replace_when_the_hand_over_fails()
        {
            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.Move(_series, _magazine, _chapterFile, It.IsAny<List<int>>(), It.IsAny<List<WorkFileWork>>(), It.IsAny<string>()))
                  .Returns((RenamedWorkFile)null);

            Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(_chapterFile, DeleteMediaFileReason.Upgrade), Times.Once());
        }
    }
}
