using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UpgradeLinkedCopyFixture : CoreTest<UpgradeMediaFileService>
    {
        private Series _series;
        private Series _magazine;
        private QualityProfile _magazineProfile;
        private WorkFile _oldFile;
        private WorkFile _copy;
        private WorkFile _newFile;
        private LocalWork _localWork;
        private string _copyPath;

        [SetUp]
        public void Setup()
        {
            _magazineProfile = new QualityProfile { Name = "Magazine", Items = Qualities.QualityFixture.GetDefaultQualities() };
            _series = new Series { Id = 1, Path = @"C:\Test\Manga\Series Title".AsOsAgnostic(), QualityProfile = new QualityProfile { PartialUpgradeAllowed = true } };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Manga\Weekly Series Title Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine, QualityProfile = _magazineProfile };

            var chapter = new Work { Id = 823, SeriesId = 1, Kind = WorkKind.Chapter, FileState = WorkFileState.Direct };
            _oldFile = new WorkFile { Id = 5, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Quality = new QualityModel(Quality.ScanLQ), Works = new List<Work> { chapter } };
            _copy = new WorkFile { Id = 6, SeriesId = 2, RelativePath = "Series Title Magazine - Series Title 823.cbz", Quality = new QualityModel(Quality.ScanLQ), Works = new List<Work> { chapter } };
            _newFile = new WorkFile { Quality = new QualityModel(Quality.RetailHQ) };
            chapter.WorkFiles = new List<WorkFile> { _oldFile };
            _localWork = new LocalWork { Series = _series, Works = new List<Work> { chapter } };
            _copyPath = Path.Combine(_magazine.Path, _copy.RelativePath);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(new WorkCoverage { Files = new List<WorkFile> { _oldFile } });

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(It.IsAny<Series>(), It.IsAny<List<int>>(), null))
                  .Returns(new List<Series>());

            Mocker.GetMock<ILinkedWorkFileService>().Setup(s => s.FindCopies(_oldFile)).Returns(new List<WorkFile> { _copy });
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Returns(_magazine);
            Mocker.GetMock<ICustomFormatCalculationService>().Setup(s => s.ParseCustomFormat(It.IsAny<WorkFile>(), It.IsAny<Series>())).Returns(new List<CustomFormat>());

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(Path.GetDirectoryName(_series.Path))).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.GetParentFolder(It.IsAny<string>())).Returns<string>(c => Path.GetDirectoryName(c));
        }

        private void GivenMagazineWantsUpgrade(bool wants)
        {
            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.CutoffNotMet(_magazineProfile, _copy.Quality, It.IsAny<List<CustomFormat>>(), _newFile.Quality))
                  .Returns(wants);

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsUpgradable(_magazineProfile, _copy.Quality, It.IsAny<List<CustomFormat>>(), _newFile.Quality, It.IsAny<List<CustomFormat>>()))
                  .Returns(UpgradeableRejectReason.None);

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsUpgradeAllowed(_magazineProfile, _copy.Quality, It.IsAny<List<CustomFormat>>(), _newFile.Quality, It.IsAny<List<CustomFormat>>()))
                  .Returns(true);
        }

        private void VerifyKept()
        {
            Subject.UpgradeWorkFile(_newFile, _localWork);

            _localWork.ReplacedCopies.Should().BeEmpty();
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_keep_copy_when_quality_is_disabled_in_holder_profile()
        {
            GivenMagazineWantsUpgrade(true);
            _magazineProfile.Items.Single(i => i.Quality == Quality.RetailHQ).Allowed = false;

            VerifyKept();
        }

        [Test]
        public void should_keep_copy_below_holder_minimum_format_score()
        {
            GivenMagazineWantsUpgrade(true);
            _magazineProfile.MinFormatScore = 10;

            VerifyKept();
        }

        [Test]
        public void should_keep_copy_when_holder_disallows_upgrades()
        {
            GivenMagazineWantsUpgrade(true);
            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsUpgradeAllowed(_magazineProfile, _copy.Quality, It.IsAny<List<CustomFormat>>(), _newFile.Quality, It.IsAny<List<CustomFormat>>()))
                  .Returns(false);

            VerifyKept();
        }

        [Test]
        public void should_keep_copy_holding_more_works_than_the_new_file()
        {
            GivenMagazineWantsUpgrade(true);
            _copy.Works = new List<Work> { new() { Id = 823 }, new() { Id = 824 } };

            VerifyKept();
        }

        [Test]
        public void should_keep_copy_of_another_chapter_part_layout()
        {
            GivenMagazineWantsUpgrade(true);
            _newFile.IsChapterPart = true;
            _newFile.ChapterPart = 1;
            _newFile.ChapterPartTotal = 2;

            VerifyKept();
        }

        private static bool IsBackup(string path)
        {
            return path.Contains(".ocularr-upgrade-") && Path.GetFileName(path) == "Series Title - c823.cbz";
        }

        [Test]
        public void should_ask_the_other_series_profile()
        {
            GivenMagazineWantsUpgrade(true);

            Subject.UpgradeWorkFile(_newFile, _localWork);

            Mocker.GetMock<IUpgradableSpecification>()
                  .Verify(v => v.CutoffNotMet(_magazineProfile, _copy.Quality, It.IsAny<List<CustomFormat>>(), _newFile.Quality), Times.Once());
            Mocker.GetMock<IUpgradableSpecification>()
                  .Verify(v => v.IsUpgradable(_magazineProfile, _copy.Quality, It.IsAny<List<CustomFormat>>(), _newFile.Quality, It.IsAny<List<CustomFormat>>()), Times.Once());
        }

        [Test]
        public void should_delete_old_file_without_recycling_when_a_series_keeps_its_copy()
        {
            GivenMagazineWantsUpgrade(false);

            var result = Subject.UpgradeWorkFile(_newFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.Is<string>(p => IsBackup(p))), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_oldFile, DeleteMediaFileReason.Upgrade), Times.Once());
            result.OldFiles.Single().RecycleBinPath.Should().BeNull();
            _localWork.ReplacedCopies.Should().BeEmpty();
        }

        [Test]
        public void should_move_old_file_to_keeper_whose_copy_is_missing()
        {
            GivenMagazineWantsUpgrade(false);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(_copyPath)).Returns(false);

            Subject.UpgradeWorkFile(_newFile, _localWork);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(It.Is<string>(p => IsBackup(p)), _copyPath, It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.Is<string>(p => IsBackup(p))), Times.Never());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_recycle_kept_folder_holding_extra_files()
        {
            GivenMagazineWantsUpgrade(false);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(It.Is<string>(p => IsBackup(p) || p == Path.Combine(_series.Path, _oldFile.RelativePath)))).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.GetFiles(It.Is<string>(p => IsBackup(p)), true)).Returns<string, bool>((p, r) => new[] { Path.Combine(p, "001.jpg"), Path.Combine(p, "notes.txt") });

            Subject.UpgradeWorkFile(_newFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.Is<string>(p => IsBackup(p)), It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(It.Is<string>(p => IsBackup(p)), true), Times.Never());
        }

        [Test]
        public void should_not_restore_copy_of_series_whose_root_folder_is_missing()
        {
            GivenMagazineWantsUpgrade(false);
            _magazine.Path = @"C:\Offline\Weekly Series Title Magazine".AsOsAgnostic();
            _copyPath = Path.Combine(_magazine.Path, _copy.RelativePath);
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(_copyPath)).Returns(false);

            Subject.UpgradeWorkFile(_newFile, _localWork);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(It.Is<string>(p => IsBackup(p)), _copyPath, It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.Is<string>(p => IsBackup(p))), Times.Once());
        }

        [Test]
        public void should_recycle_old_file_when_every_holder_wants_the_upgrade()
        {
            GivenMagazineWantsUpgrade(true);

            Subject.UpgradeWorkFile(_newFile, _localWork);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteMedia(It.Is<string>(p => IsBackup(p)), It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.Is<string>(p => IsBackup(p))), Times.Never());
        }

        [Test]
        public void should_list_wanting_holders_as_replaced_copies()
        {
            GivenMagazineWantsUpgrade(true);

            Subject.UpgradeWorkFile(_newFile, _localWork);

            _localWork.ReplacedCopies.Should().ContainSingle().Which.Should().BeSameAs(_copy);
        }
    }
}
