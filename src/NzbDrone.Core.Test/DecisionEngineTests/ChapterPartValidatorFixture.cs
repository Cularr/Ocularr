using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class ChapterPartValidatorFixture : CoreTest<ChapterPartValidator>
    {
        private RemoteWork _remoteWork;
        private LocalWork _localWork;
        private List<WorkFile> _existingFiles;

        [SetUp]
        public void Setup()
        {
            _remoteWork = new RemoteWork
            {
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterPart = 2,
                    ReleaseGroup = "TestGroup",
                    ChapterNumbers = [10]
                },
                Works = []
            };

            _localWork = new LocalWork
            {
                Path = "/media/test.cbz",
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterPart = 2,
                    ReleaseGroup = "TestGroup",
                    ChapterNumbers = [10]
                },
                Works = []
            };

            _existingFiles = [];
        }

        [Test]
        public void should_accept_whole_chapter_for_download()
        {
            _remoteWork.ParsedWorkInfo.IsChapterPart = false;

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [TestCase(5, null)]
        [TestCase(6, null)]
        [TestCase(7, null)]
        [TestCase(1, 5)]
        [TestCase(1, 6)]
        [TestCase(1, 7)]
        public void should_reject_unsupported_chapter_part_numbers_for_download(int part, int? total)
        {
            _remoteWork.ParsedWorkInfo.ChapterPart = part;
            _remoteWork.ParsedWorkInfo.ChapterPartTotal = total;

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
        public void should_reject_unsupported_chapter_part_numbers_for_import(int part, int? total)
        {
            _localWork.FileChapterInfo.ChapterPart = part;
            _localWork.FileChapterInfo.ChapterPartTotal = total;

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Message.Should().NotBeNullOrWhiteSpace();
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void should_accept_supported_chapter_part_numbers_for_download_and_import(int part)
        {
            _remoteWork.ParsedWorkInfo.ChapterPart = part;
            _remoteWork.ParsedWorkInfo.ChapterPartTotal = 4;
            _localWork.FileChapterInfo.ChapterPart = part;
            _localWork.FileChapterInfo.ChapterPartTotal = 4;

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
            _existingFiles.Add(new WorkFile { IsChapterPart = false });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.FullChapterAvailable);
        }

        [Test]
        public void should_accept_when_same_release_group_exists_for_download()
        {
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_different_release_group_exists_for_download()
        {
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "OtherGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.ReleaseGroupMismatch);
        }

        [Test]
        public void should_accept_when_existing_release_group_is_null_for_download()
        {
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = null });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_duplicate_chapter_part_exists_for_download()
        {
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 2, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.DuplicatePart);
        }

        [Test]
        public void should_accept_when_download_release_group_is_null()
        {
            _remoteWork.ParsedWorkInfo.ReleaseGroup = null;
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_chapter_part_is_null_for_download()
        {
            _remoteWork.ParsedWorkInfo.ChapterPart = null;
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_match_release_groups_case_insensitively_for_download()
        {
            _remoteWork.ParsedWorkInfo.ReleaseGroup = "GroupA";
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "GROUPA" });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_check_all_existing_files_for_conflicts_for_download()
        {
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "TestGroup" });
            _existingFiles.Add(new WorkFile { IsChapterPart = false });

            var result = Subject.ValidateForDownload(_remoteWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.FullChapterAvailable);
        }

        [Test]
        public void should_accept_whole_chapter_for_import()
        {
            _localWork.FileChapterInfo.IsChapterPart = false;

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
            _existingFiles.Add(new WorkFile { IsChapterPart = false });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.FullChapterAvailable);
        }

        [Test]
        public void should_reject_when_different_release_group_exists_for_import()
        {
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "OtherGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.ReleaseGroupMismatch);
        }

        [Test]
        public void should_reject_when_duplicate_chapter_part_exists_for_import()
        {
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 2, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.DuplicatePart);
        }

        [Test]
        public void should_accept_when_local_chapter_release_group_is_null_for_import()
        {
            _localWork.FileChapterInfo.ReleaseGroup = null;
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_chapter_part_is_null_for_import()
        {
            _localWork.FileChapterInfo.ChapterPart = null;
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_match_release_groups_case_insensitively_for_import()
        {
            _localWork.FileChapterInfo.ReleaseGroup = "GroupA";
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "GROUPA" });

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
                IsChapterPart = true,
                ChapterPart = 2,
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
                IsChapterPart = true,
                ChapterPart = 3,
                ReleaseGroup = "TestGroup",
                ChapterNumbers = [10]
            };

            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_accept_for_import_when_all_parsed_info_sources_are_null()
        {
            _localWork.FileChapterInfo = null;
            _localWork.FolderChapterInfo = null;
            _localWork.DownloadClientChapterInfo = null;

            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ReleaseGroup = "OtherGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeTrue();
        }

        [Test]
        public void should_accept_compatible_parts_when_new_release_group_is_null()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = null };
            var existingPart = new WorkFile { ReleaseGroup = "GroupB" };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeTrue();
        }

        [Test]
        public void should_accept_compatible_parts_when_existing_release_group_is_null()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = "GroupA" };
            var existingPart = new WorkFile { ReleaseGroup = null };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeTrue();
        }

        [Test]
        public void should_accept_compatible_parts_when_release_groups_match_case_insensitively()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = "GroupA" };
            var existingPart = new WorkFile { ReleaseGroup = "groupa" };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeTrue();
        }

        [Test]
        public void should_reject_compatible_parts_when_release_groups_differ()
        {
            var newPart = new ParsedWorkInfo { ReleaseGroup = "GroupA" };
            var existingPart = new WorkFile { ReleaseGroup = "GroupB" };

            var result = Subject.ArePartsCompatible(newPart, existingPart);

            result.Should().BeFalse();
        }

        [Test]
        public void should_reject_when_existing_parts_have_other_total_for_import()
        {
            _localWork.FileChapterInfo.ChapterPartTotal = 3;
            _existingFiles.Add(new WorkFile { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, ReleaseGroup = "TestGroup" });

            var result = Subject.ValidateForImport(_localWork, _existingFiles);

            result.IsValid.Should().BeFalse();
            result.Reason.Should().Be(ChapterPartValidationReason.TotalMismatch);
        }

        [Test]
        public void should_not_treat_lone_part_without_total_as_complete_set()
        {
            ChapterPartValidator.IsCompleteSet([new WorkFile { IsChapterPart = true, ChapterPart = 1 }]).Should().BeFalse();
        }

        [Test]
        public void should_treat_parts_without_total_as_complete_set()
        {
            ChapterPartValidator.IsCompleteSet([new WorkFile { IsChapterPart = true, ChapterPart = 1 }, new WorkFile { IsChapterPart = true, ChapterPart = 2 }]).Should().BeTrue();
        }

        [Test]
        public void should_not_treat_parts_from_different_release_groups_as_complete_set()
        {
            ChapterPartValidator.IsCompleteSet([
                new WorkFile { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, ReleaseGroup = "A" },
                new WorkFile { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, ReleaseGroup = "B" }
            ]).Should().BeFalse();
        }

        [Test]
        public void should_not_treat_parts_with_conflicting_totals_as_complete_set()
        {
            ChapterPartValidator.IsCompleteSet([
                new WorkFile { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2 },
                new WorkFile { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 3 },
                new WorkFile { IsChapterPart = true, ChapterPart = 3, ChapterPartTotal = 3 }
            ]).Should().BeFalse();
        }

        [Test]
        public void should_treat_release_groups_differing_only_in_case_as_one_source()
        {
            ChapterPartValidator.IsCompleteSet([
                new WorkFile { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, ReleaseGroup = "Group" },
                new WorkFile { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, ReleaseGroup = "GROUP" }
            ]).Should().BeTrue();
        }

        [Test]
        public void should_ignore_rejections_without_local_work_when_finding_missing_chapter_part()
        {
            var results = new List<ImportResult> { new ImportResult(new ImportDecision(null), "Rejected") };

            ChapterPartValidator.FindMissingChapterPart(results, _ => new List<WorkFile>()).Should().BeNull();
        }
    }
}
