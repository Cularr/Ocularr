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
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class SplitChapterSpecificationFixture : CoreTest<SplitChapterSpecification>
    {
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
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
                Works = [new Work { Id = 1 }]
            };

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(It.IsAny<int>()))
                .Returns([]);
        }

        [Test]
        public void should_accept_non_split_chapter()
        {
            _localWork.FileChapterInfo.IsSplitChapter = false;

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_validator_passes()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_full_chapter_exists()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.FullChapterAvailable, "Full chapter exists"));

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterFullExists);
        }

        [Test]
        public void should_reject_with_release_group_mismatch_reason()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.ReleaseGroupMismatch, "Mismatch"));

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterReleaseGroupMismatch);
        }

        [Test]
        public void should_reject_with_duplicate_part_reason()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.DuplicatePart, "Duplicate"));

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterDuplicate);
        }

        [Test]
        public void should_reject_with_generic_incompatible_reason_for_unknown_validation_reason()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.NamingPatternMismatch, "Naming mismatch"));

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterIncompatible);
        }

        [Test]
        public void should_collect_existing_split_files_from_all_chapters()
        {
            _localWork.Works =
            [
                new Work { Id = 10 },
                new Work { Id = 20 }
            ];

            var chapter10Files = new List<WorkFile> { new WorkFile { Id = 100 } };
            var chapter20Files = new List<WorkFile> { new WorkFile { Id = 200 } };
            List<WorkFile> filesPassedToValidator = null;

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(10))
                .Returns(chapter10Files);
            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(20))
                .Returns(chapter20Files);
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Callback<LocalWork, List<WorkFile>>((_, files) => filesPassedToValidator = files)
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeTrue();
            filesPassedToValidator.Should().NotBeNull();
            filesPassedToValidator.Should().HaveCount(2);
            filesPassedToValidator.Should().Contain(chapter10Files[0]);
            filesPassedToValidator.Should().Contain(chapter20Files[0]);
        }

        [Test]
        public void should_reject_split_when_parts_of_chapter_hold_files()
        {
            var chapter = new Work { Id = 1, SeriesId = 5, Kind = WorkKind.Chapter };
            var part = new Work { Id = 2, SeriesId = 5, Kind = WorkKind.PartialChapter };
            var partFile = new WorkFile { Id = 20, SeriesId = 5 };
            var seriesWorks = new SeriesWorks { Works = [chapter, part] };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });
            _localWork.Works = [chapter];

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetSeriesWorks(5))
                .Returns(seriesWorks);

            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Accept());

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(part.Id))
                .Returns([partFile]);

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.SplitChapterPartsExist);
        }

        [Test]
        public void should_ignore_split_files_of_another_series()
        {
            _localWork.Works = [new Work { Id = 10, SeriesId = 5 }];
            var own = new WorkFile { Id = 100, SeriesId = 5 };
            var other = new WorkFile { Id = 200, SeriesId = 6 };
            List<WorkFile> filesPassedToValidator = null;

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(10))
                .Returns([own, other]);
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Callback<LocalWork, List<WorkFile>>((_, files) => filesPassedToValidator = files)
                .Returns(SplitChapterValidationResult.Accept());

            Subject.IsSatisfiedBy(_localWork, null);

            filesPassedToValidator.Should().Equal(own);
        }

        [Test]
        public void should_not_reject_split_when_parts_are_held_by_another_series()
        {
            var chapter = new Work { Id = 1, SeriesId = 5, Kind = WorkKind.Chapter };
            var part = new Work { Id = 2, SeriesId = 5, Kind = WorkKind.PartialChapter };
            var seriesWorks = new SeriesWorks { Works = [chapter, part] };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });
            _localWork.Works = [chapter];

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetSeriesWorks(5))
                .Returns(seriesWorks);
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForImport(It.IsAny<LocalWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Accept());
            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(part.Id))
                .Returns([new WorkFile { Id = 20, SeriesId = 6 }]);

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeTrue();
        }
    }
}
