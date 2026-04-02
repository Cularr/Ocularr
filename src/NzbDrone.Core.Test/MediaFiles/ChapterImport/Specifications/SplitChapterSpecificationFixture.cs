using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class SplitChapterSpecificationFixture : CoreTest<SplitChapterSpecification>
    {
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _localChapter = new LocalChapter
            {
                Path = "/media/test.cbz",
                FileChapterInfo = new ParsedChapterInfo
                {
                    IsSplitChapter = true,
                    SplitPart = 2,
                    ReleaseGroup = "TestGroup",
                    ChapterNumbers = [10]
                },
                Chapters = [new Comic.Chapter { Id = 1 }]
            };

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetSplitFilesForChapter(It.IsAny<int>()))
                .Returns([]);
        }

        [Test]
        public void should_accept_non_split_chapter()
        {
            _localChapter.FileChapterInfo.IsSplitChapter = false;

            var result = Subject.IsSatisfiedBy(_localChapter, null);

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_validator_passes()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalChapter>(), It.IsAny<List<ChapterFile>>()))
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_localChapter, null);

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_full_chapter_exists()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalChapter>(), It.IsAny<List<ChapterFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.FullChapterAvailable, "Full chapter exists"));

            var result = Subject.IsSatisfiedBy(_localChapter, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterFullExists);
        }

        [Test]
        public void should_reject_with_release_group_mismatch_reason()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalChapter>(), It.IsAny<List<ChapterFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.ReleaseGroupMismatch, "Mismatch"));

            var result = Subject.IsSatisfiedBy(_localChapter, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterReleaseGroupMismatch);
        }

        [Test]
        public void should_reject_with_duplicate_part_reason()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalChapter>(), It.IsAny<List<ChapterFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.DuplicatePart, "Duplicate"));

            var result = Subject.IsSatisfiedBy(_localChapter, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterDuplicate);
        }

        [Test]
        public void should_reject_with_generic_incompatible_reason_for_unknown_validation_reason()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalChapter>(), It.IsAny<List<ChapterFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.NamingPatternMismatch, "Naming mismatch"));

            var result = Subject.IsSatisfiedBy(_localChapter, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterIncompatible);
        }

        [Test]
        public void should_collect_existing_split_files_from_all_chapters()
        {
            _localChapter.Chapters =
            [
                new Comic.Chapter { Id = 10 },
                new Comic.Chapter { Id = 20 }
            ];

            var chapter10Files = new List<ChapterFile> { new ChapterFile { Id = 100 } };
            var chapter20Files = new List<ChapterFile> { new ChapterFile { Id = 200 } };
            List<ChapterFile> filesPassedToValidator = null;

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetSplitFilesForChapter(10))
                .Returns(chapter10Files);
            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetSplitFilesForChapter(20))
                .Returns(chapter20Files);
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalChapter>(), It.IsAny<List<ChapterFile>>()))
                .Callback<LocalChapter, List<ChapterFile>>((_, files) => filesPassedToValidator = files)
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_localChapter, null);

            result.Accepted.Should().BeTrue();
            filesPassedToValidator.Should().NotBeNull();
            filesPassedToValidator.Should().HaveCount(2);
            filesPassedToValidator.Should().Contain(chapter10Files[0]);
            filesPassedToValidator.Should().Contain(chapter20Files[0]);
        }
    }
}
