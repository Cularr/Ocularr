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
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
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
            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(It.IsAny<WorkFile>()))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(It.IsAny<Series>(), It.IsAny<List<int>>(), null))
                  .Returns(new List<Series>());

            Mocker.GivenOwnFileCoverage();

            _localWork = new LocalWork();
            _localWork.Series = new Series
            {
                Path = @"C:\Test\Series\Series".AsOsAgnostic(),
                QualityProfile = new QualityProfile()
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
                                                    RelativePath = @"Volume 01\30.series.title.v01c01.pdf",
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
                                                    RelativePath = @"Volume 01\30.series.title.v01c01.pdf",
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
                                                    RelativePath = @"Volume 01\30.series.title.v01c01.pdf",
                                                }
                                            })
                                            .TheNext(1)
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>
                                            {
                                                new WorkFile
                                                {
                                                    Id = 2,
                                                    RelativePath = @"Volume 01\30.series.title.s01e02.avi",
                                                }
                                            })
                                            .Build()
                                            .ToList();
        }

        private HashSet<string> GivenDiskWithExistingFiles()
        {
            var media = _localWork.Works
                                  .SelectMany(w => w.WorkFiles.Value)
                                  .Select(f => Path.Combine(_localWork.Series.Path, f.RelativePath))
                                  .ToHashSet();

            var folders = new HashSet<string> { Directory.GetParent(_localWork.Series.Path).FullName };

            bool InFolder(string path, string folder) => path.StartsWith(folder + Path.DirectorySeparatorChar);

            var disk = Mocker.GetMock<IDiskProvider>();

            disk.Setup(s => s.FolderExists(It.IsAny<string>()))
                .Returns<string>(folders.Contains);

            disk.Setup(s => s.CreateFolder(It.IsAny<string>()))
                .Callback<string>(p => folders.Add(p));

            disk.Setup(s => s.FileExists(It.IsAny<string>()))
                .Returns<string>(media.Contains);

            disk.Setup(s => s.FolderEmpty(It.IsAny<string>()))
                .Returns<string>(p => !media.Any(m => InFolder(m, p)));

            disk.Setup(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), false))
                .Callback<string, string, bool>((source, destination, _) =>
                {
                    media.Remove(source).Should().BeTrue();
                    media.Add(destination);
                });

            disk.Setup(s => s.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>()))
                .Callback<string, bool>((path, _) =>
                {
                    media.RemoveWhere(m => InFolder(m, path));
                    folders.Remove(path);
                });

            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()))
                  .Returns<string, string>((path, subfolder) =>
                  {
                      media.Remove(path).Should().BeTrue();

                      return Path.Combine("recycle", Path.GetFileName(path));
                  });

            return media;
        }

        [Test]
        public void should_delete_single_chapter_file_once()
        {
            GivenSingleChapterWithSingleWorkFile();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_not_delete_other_chapter_parts_of_the_chapter()
        {
            _localWork.Works = Builder<Work>.CreateListOfSize(1)
                                            .All()
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>
                                            {
                                                new WorkFile { Id = 1, RelativePath = @"Volume 01\30.series.title.v01c01.part1.cbz", IsChapterPart = true, ChapterPart = 1 },
                                                new WorkFile { Id = 2, RelativePath = @"Volume 01\30.series.title.v01c01.part2.cbz", IsChapterPart = true, ChapterPart = 2 }
                                            })
                                            .Build()
                                            .ToList();
            _localWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = 2 };

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.Is<string>(p => p.Contains("part2")), It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.Is<string>(p => p.Contains("part1")), It.IsAny<string>()), Times.Never());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_delete_old_parts_beyond_new_total_only_for_complete_set(bool completeSet)
        {
            _localWork.Works = Builder<Work>.CreateListOfSize(1)
                                            .All()
                                            .With(e => e.FileState = WorkFileState.Direct)
                                            .With(e => e.WorkFiles = new List<WorkFile>
                                            {
                                                new WorkFile { Id = 1, RelativePath = @"Volume 01\30.series.title.v01c01.part1.cbz", IsChapterPart = true, ChapterPart = 1 },
                                                new WorkFile { Id = 2, RelativePath = @"Volume 01\30.series.title.v01c01.part2.cbz", IsChapterPart = true, ChapterPart = 2 },
                                                new WorkFile { Id = 3, RelativePath = @"Volume 01\30.series.title.v01c01.part3.cbz", IsChapterPart = true, ChapterPart = 3 }
                                            })
                                            .Build()
                                            .ToList();
            _localWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = 1 };
            _localWork.CompleteChapterPartSetTotal = completeSet ? 2 : null;

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.Is<string>(p => p.Contains("part1")), It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.Is<string>(p => p.Contains("part3")), It.IsAny<string>()), completeSet ? Times.Once() : Times.Never());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.Is<string>(p => p.Contains("part2")), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_the_same_chapter_file_only_once()
        {
            GivenMultipleChaptersWithSingleWorkFile();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_multiple_different_chapter_files()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_restore_existing_file_when_moving_new_file_fails()
        {
            GivenSingleChapterWithSingleWorkFile();
            var existingPath = Path.Combine(_localWork.Series.Path, _localWork.Works.Single().WorkFiles.Value.Single().RelativePath);

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_workFile, _localWork))
                  .Throws(new IOException("Disk full"));

            Assert.Throws<IOException>(() => Subject.UpgradeWorkFile(_workFile, _localWork));

            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(It.Is<string>(p => p.Contains(".ocularr-upgrade")), existingPath, false), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<WorkFile>(), It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }

        [Test]
        public void should_recycle_existing_file_only_after_new_file_is_in_place()
        {
            GivenSingleChapterWithSingleWorkFile();
            var deleted = false;

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_workFile, _localWork))
                  .Callback(() => deleted.Should().BeFalse())
                  .Returns(_workFile);

            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()))
                  .Callback(() => deleted = true);

            Subject.UpgradeWorkFile(_workFile, _localWork);

            deleted.Should().BeTrue();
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

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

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

        private (Work Volume, Work Chapter, WorkFile VolumeFile, WorkFile ChapterFile) GivenVolumeWithChapterFile(bool volumeHeld)
        {
            var volumeFile = new WorkFile { Id = 10, RelativePath = @"Volume 01olume.cbz" };
            var chapterFile = new WorkFile { Id = 11, RelativePath = @"Volume 01\chapter.cbz" };
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, FileState = volumeHeld ? WorkFileState.Direct : WorkFileState.Indirect, WorkFiles = volumeHeld ? new List<WorkFile> { volumeFile } : new List<WorkFile>() };
            var chapter = new Work { Id = 2, Kind = WorkKind.Chapter, FileState = volumeHeld ? WorkFileState.Indirect : WorkFileState.Direct, WorkFiles = volumeHeld ? new List<WorkFile>() : new List<WorkFile> { chapterFile } };
            var other = new Work { Id = 3, Kind = WorkKind.Chapter, FileState = volumeHeld ? WorkFileState.Indirect : WorkFileState.Missing, WorkFiles = new List<WorkFile>() };

            var seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { volume, chapter, other },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id },
                    new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = other.Id }
                }
            };

            var fileWorks = new Dictionary<int, List<Work>>
            {
                { volumeFile.Id, new List<Work> { volume } },
                { chapterFile.Id, new List<Work> { chapter } }
            };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, seriesWorks, f => fileWorks[f.Id]));

            return (volume, chapter, volumeFile, chapterFile);
        }

        [Test]
        public void should_delete_chapter_files_covered_by_imported_volume()
        {
            var (volume, _, _, chapterFile) = GivenVolumeWithChapterFile(false);
            _localWork.Works = new List<Work> { volume };

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(chapterFile, DeleteMediaFileReason.Upgrade), Times.Once());
        }

        [Test]
        public void should_keep_held_volume_when_importing_chapter()
        {
            var (_, chapter, volumeFile, _) = GivenVolumeWithChapterFile(true);
            _localWork.Works = new List<Work> { chapter };

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(volumeFile, It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }

        [Test]
        public void should_keep_multi_chapter_file_when_partial_upgrade_is_allowed()
        {
            var sharedFile = new WorkFile { Id = 30, RelativePath = @"Volume 01\shared.cbz" };
            var chapter = new Work { Id = 31, Kind = WorkKind.Chapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { sharedFile } };
            var other = new Work { Id = 32, Kind = WorkKind.Chapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { sharedFile } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, null, f => new List<Work> { chapter, other }));

            _localWork.Series.QualityProfile.Value.PartialUpgradeAllowed = true;
            _localWork.Works = new List<Work> { chapter };

            Subject.UpgradeWorkFile(_workFile, _localWork);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(sharedFile, It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }

        [Test]
        public void should_recycle_every_backup_from_shared_folder()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();
            var media = GivenDiskWithExistingFiles();

            var result = Subject.UpgradeWorkFile(_workFile, _localWork);

            media.Should().BeEmpty();
            result.OldFiles.Should().OnlyContain(f => f.RecycleBinPath != null);
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(It.Is<string>(p => p.Contains(".ocularr-upgrade")), false), Times.Once());
        }

        [Test]
        public void should_restore_every_backup_when_moving_new_file_fails()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();
            var media = GivenDiskWithExistingFiles();
            var existing = media.ToList();

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_workFile, _localWork))
                  .Throws(new IOException("Disk full"));

            Assert.Throws<IOException>(() => Subject.UpgradeWorkFile(_workFile, _localWork));

            media.Should().BeEquivalentTo(existing);
        }

        [Test]
        public void should_restore_first_backup_when_moving_second_aside_fails()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();
            var media = GivenDiskWithExistingFiles();
            var existing = media.ToList();
            var second = Path.Combine(_localWork.Series.Path, _localWork.Works[1].WorkFiles.Value.Single().RelativePath);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.MoveFile(second, It.IsAny<string>(), false))
                  .Throws(new IOException("Access denied"));

            Assert.Throws<IOException>(() => Subject.UpgradeWorkFile(_workFile, _localWork));

            media.Should().BeEquivalentTo(existing);
            Mocker.GetMock<IMoveWorkFiles>().Verify(v => v.MoveWorkFile(It.IsAny<WorkFile>(), It.IsAny<LocalWork>()), Times.Never());
        }

        [Test]
        public void should_keep_restoring_when_one_restore_fails()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();
            var media = GivenDiskWithExistingFiles();
            var first = Path.Combine(_localWork.Series.Path, _localWork.Works[0].WorkFiles.Value.Single().RelativePath);
            var second = Path.Combine(_localWork.Series.Path, _localWork.Works[1].WorkFiles.Value.Single().RelativePath);

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_workFile, _localWork))
                  .Throws(new IOException("Disk full"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.MoveFile(It.IsAny<string>(), first, false))
                  .Throws(new IOException("Access denied"));

            Assert.Throws<IOException>(() => Subject.UpgradeWorkFile(_workFile, _localWork)).Message.Should().Be("Disk full");

            media.Should().Contain(second);
            media.Should().ContainSingle(m => m.Contains(".ocularr-upgrade"));
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_finish_upgrade_when_recycling_one_backup_fails()
        {
            GivenMultipleChaptersWithMultipleWorkFiles();
            var media = GivenDiskWithExistingFiles();
            var recycled = 0;

            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()))
                  .Returns<string, string>((path, _) =>
                  {
                      if (++recycled == 1)
                      {
                          throw new IOException("Recycle bin full");
                      }

                      media.Remove(path).Should().BeTrue();

                      return path;
                  });

            Subject.UpgradeWorkFile(_workFile, _localWork);

            media.Should().ContainSingle(m => m.Contains(".ocularr-upgrade"));
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<WorkFile>(), DeleteMediaFileReason.Upgrade), Times.Exactly(2));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_finish_upgrade_when_writing_tags_fails()
        {
            GivenSingleChapterWithSingleWorkFile();

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(_workFile, _localWork))
                  .Returns(_workFile);

            Mocker.GetMock<IComicTagService>()
                  .Setup(s => s.WriteTags(_workFile, true, It.IsAny<bool>()))
                  .Throws(new IOException("Disk error"));

            var result = Subject.UpgradeWorkFile(_workFile, _localWork);

            result.WorkFile.Should().BeSameAs(_workFile);
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<WorkFile>(), DeleteMediaFileReason.Upgrade), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
