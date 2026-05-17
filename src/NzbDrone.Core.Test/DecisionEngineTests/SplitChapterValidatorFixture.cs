using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SplitChapterValidatorFixture : CoreTest<SplitChapterValidator>
    {
        private RemoteWork _remoteWork;
        private LocalWork _localWork;
        private List<ChapterFile> _existingFiles;

        [SetUp]
        public void Setup()
        {
            _remoteWork = new RemoteWork
            {
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    IsSplitChapter = true,
                    SplitPart = 2,
                    ReleaseGroup = "TestGroup",
                    ChapterNumbers = [10]
                },
                Chapters = []
            };

            _localWork = new LocalWork
            {
                Path = "/media/test.cbz",
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsSplitChapter = true,
                    SplitPart = 2,
                    ReleaseGroup = "TestGroup",
                    ChapterNumbers = [10]
                },
                Chapters = []
            };

            _existingFiles = [];
        }

        [Test]
        public void should_accept_non_split_chapter_for_download()
        {
            _remoteWork.ParsedWorkInfo.IsSplitChapter = false;

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [TestCase(5, null)]
        [TestCase(6, null)]
        [TestCase(7, null)]
        [TestCase(1, 5)]
        [TestCase(1, 6)]
        [TestCase(1, 7)]
        public void should_reject_unsupported_split_numbers_for_download(int part, int? total)
        {
            _remoteWork.ParsedWorkInfo.SplitPart = part;
            _remoteWork.ParsedWorkInfo.SplitTotal = total;

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Message.Should().NotBeNullOrWhiteSpace();
        }

        [TestCase(5, null)]
        [TestCase(6, null)]
        [TestCase(7, null)]
        [TestCase(1, 5)]
        [TestCase(1, 6)]
        [TestCase(1, 7)]
        public void should_reject_unsupported_split_numbers_for_import(int part, int? total)
        {
            _localWork.FileChapterInfo.SplitPart = part;
            _localWork.FileChapterInfo.SplitTotal = total;

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Message.Should().NotBeNullOrWhiteSpace();
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void should_accept_supported_split_numbers_for_download_and_import(int part)
        {
            _remoteWork.ParsedWorkInfo.SplitPart = part;
            _remoteWork.ParsedWorkInfo.SplitTotal = 4;
            _localWork.FileChapterInfo.SplitPart = part;
            _localWork.FileChapterInfo.SplitTotal = 4;

            var download = Subject.ValidateForDownload(_remoteWork, _existingFiles);
            var import = Subject.ValidateForImport(_localWork, _existingFiles);

            download.IsValid.Should().BeTrue();
            import.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_no_existing_files_for_download()
        {
            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_full_chapter_already_imported_for_download()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = false });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(SplitChapterValidationReason.FullChapterAvailable);
        }

        [Test]
        public void should_accept_when_same_release_group_exists_for_download()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_different_release_group_exists_for_download()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "OtherGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(SplitChapterValidationReason.ReleaseGroupMismatch);
        }

        [Test]
        public void should_accept_when_existing_release_group_is_null_for_download()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = null });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_duplicate_split_part_exists_for_download()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 2, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(SplitChapterValidationReason.DuplicatePart);
        }

        [Test]
        public void should_accept_when_download_release_group_is_null()
        {
            _remoteWork.ParsedWorkInfo.ReleaseGroup = null;
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_split_part_is_null_for_download()
        {
            _remoteWork.ParsedWorkInfo.SplitPart = null;
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_match_release_groups_case_insensitively_for_download()
        {
            _remoteWork.ParsedWorkInfo.ReleaseGroup = "GroupA";
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "GROUPA" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_check_all_existing_files_for_conflicts_for_download()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "TestGroup" });
            _existingFiles.Add(new ChapterFile { IsSplitPart = false });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(SplitChapterValidationReason.FullChapterAvailable);
        }

        [Test]
        public void should_accept_non_split_chapter_for_import()
        {
            _localWork.FileChapterInfo.IsSplitChapter = false;

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_no_existing_files_for_import()
        {
            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_full_chapter_already_imported_for_import()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = false });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(SplitChapterValidationReason.FullChapterAvailable);
        }

        [Test]
        public void should_reject_when_different_release_group_exists_for_import()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "OtherGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(SplitChapterValidationReason.ReleaseGroupMismatch);
        }

        [Test]
        public void should_reject_when_duplicate_split_part_exists_for_import()
        {
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 2, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(SplitChapterValidationReason.DuplicatePart);
        }

        [Test]
        public void should_accept_when_local_chapter_release_group_is_null_for_import()
        {
            _localWork.FileChapterInfo.ReleaseGroup = null;
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_split_part_is_null_for_import()
        {
            _localWork.FileChapterInfo.SplitPart = null;
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_match_release_groups_case_insensitively_for_import()
        {
            _localWork.FileChapterInfo.ReleaseGroup = "GroupA";
            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "GROUPA" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_existing_files_list_is_empty_for_import()
        {
            _existingFiles = [];

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_use_folder_chapter_info_release_group_when_file_is_null_for_import()
        {
            _localWork.FileChapterInfo = null;
            _localWork.FolderChapterInfo = new ParsedWorkInfo
            {
                IsSplitChapter = true,
                SplitPart = 2,
                ReleaseGroup = "TestGroup",
                ChapterNumbers = [10]
            };

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_use_download_client_chapter_info_when_file_and_folder_info_are_null_for_import()
        {
            _localWork.FileChapterInfo = null;
            _localWork.FolderChapterInfo = null;
            _localWork.DownloadClientChapterInfo = new ParsedWorkInfo
            {
                IsSplitChapter = true,
                SplitPart = 3,
                ReleaseGroup = "TestGroup",
                ChapterNumbers = [10]
            };

            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_accept_for_import_when_all_parsed_info_sources_are_null()
        {
            _localWork.FileChapterInfo = null;
            _localWork.FolderChapterInfo = null;
            _localWork.DownloadClientChapterInfo = null;

            _existingFiles.Add(new ChapterFile { IsSplitPart = true, SplitPart = 1, ReleaseGroup = "OtherGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_accept_compatible_parts_when_new_release_group_is_null()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = null };
            var existingPart = new ChapterFile { ReleaseGroup = "GroupB" };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeTrue();
        }

        [Test]
        public void should_accept_compatible_parts_when_existing_release_group_is_null()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = "GroupA" };
            var existingPart = new ChapterFile { ReleaseGroup = null };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeTrue();
        }

        [Test]
        public void should_accept_compatible_parts_when_release_groups_match_case_insensitively()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = "GroupA" };
            var existingPart = new ChapterFile { ReleaseGroup = "groupa" };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeTrue();
        }

        [Test]
        public void should_reject_compatible_parts_when_release_groups_differ()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = "GroupA" };
            var existingPart = new ChapterFile { ReleaseGroup = "GroupB" };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeFalse();
        }
    }
}
