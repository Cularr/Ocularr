using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class ChapterPartSpecificationFixture : CoreTest<ChapterPartSpecification>
    {
        private RemoteWork _remoteWork;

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
                Release = new ReleaseInfo(),
                Works = [new Work { Id = 1 }]
            };

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(It.IsAny<int>()))
                .Returns([]);
        }

        [Test]
        public void should_accept_whole_chapter()
        {
            _remoteWork.ParsedWorkInfo.IsChapterPart = false;

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_chapter_part_taken_by_partial_chapter()
        {
            _remoteWork.Works = [new Work { Id = 1, Kind = WorkKind.PartialChapter, Number = 10.2m }];

            Mocker.GetMock<IChapterPartValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(ChapterPartValidationResult.Reject(ChapterPartValidationReason.FullChapterAvailable, "Partial chapters hold files"));

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_validator_passes()
        {
            Mocker.GetMock<IChapterPartValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(ChapterPartValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_validator_fails()
        {
            Mocker.GetMock<IChapterPartValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(ChapterPartValidationResult.Reject(ChapterPartValidationReason.FullChapterAvailable, "Incompatible"));

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.ChapterPartIncompatible);
        }

        [Test]
        public void should_collect_existing_chapter_part_files_from_all_chapters()
        {
            _remoteWork.Works =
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
            Mocker.GetMock<IChapterPartValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Callback<RemoteWork, List<WorkFile>>((_, files) => filesPassedToValidator = files)
                .Returns(ChapterPartValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
            filesPassedToValidator.Should().NotBeNull();
            filesPassedToValidator.Should().HaveCount(2);
            filesPassedToValidator.Should().Contain(chapter10Files[0]);
            filesPassedToValidator.Should().Contain(chapter20Files[0]);
        }

        [Test]
        public void should_reject_chapter_part_when_partial_chapters_hold_files()
        {
            var chapter = new Work { Id = 1, SeriesId = 5, Kind = WorkKind.Chapter };
            var part = new Work { Id = 2, SeriesId = 5, Kind = WorkKind.PartialChapter };
            var partFile = new WorkFile { Id = 20, SeriesId = 5 };
            var seriesWorks = new SeriesWorks { Works = [chapter, part] };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });
            _remoteWork.Works = [chapter];

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetSeriesWorks(5))
                .Returns(seriesWorks);

            Mocker.GetMock<IChapterPartValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(ChapterPartValidationResult.Accept());

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(part.Id))
                .Returns([partFile]);

            var result = Subject.IsSatisfiedBy(_remoteWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.ChapterPartPartsExist);
        }

        [Test]
        public void should_ignore_chapter_part_files_of_another_series()
        {
            _remoteWork.Works = [new Work { Id = 10, SeriesId = 5 }];
            var own = new WorkFile { Id = 100, SeriesId = 5 };
            var other = new WorkFile { Id = 200, SeriesId = 6 };
            List<WorkFile> filesPassedToValidator = null;

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(10))
                .Returns([own, other]);
            Mocker.GetMock<IChapterPartValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Callback<RemoteWork, List<WorkFile>>((_, files) => filesPassedToValidator = files)
                .Returns(ChapterPartValidationResult.Accept());

            Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            filesPassedToValidator.Should().Equal(own);
        }

        [Test]
        public void should_not_reject_chapter_part_when_partial_chapters_are_held_by_another_series()
        {
            var chapter = new Work { Id = 1, SeriesId = 5, Kind = WorkKind.Chapter };
            var part = new Work { Id = 2, SeriesId = 5, Kind = WorkKind.PartialChapter };
            var seriesWorks = new SeriesWorks { Works = [chapter, part] };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });
            _remoteWork.Works = [chapter];

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetSeriesWorks(5))
                .Returns(seriesWorks);
            Mocker.GetMock<IChapterPartValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(ChapterPartValidationResult.Accept());
            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(part.Id))
                .Returns([new WorkFile { Id = 20, SeriesId = 6 }]);

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }
    }
}
