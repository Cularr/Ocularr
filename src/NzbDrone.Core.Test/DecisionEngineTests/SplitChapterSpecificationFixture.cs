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
    public class SplitChapterSpecificationFixture : CoreTest<SplitChapterSpecification>
    {
        private RemoteWork _remoteWork;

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
                Release = new ReleaseInfo(),
                Works = [new Work { Id = 1 }]
            };

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(It.IsAny<int>()))
                .Returns([]);
        }

        [Test]
        public void should_accept_non_split_chapter()
        {
            _remoteWork.ParsedWorkInfo.IsSplitChapter = false;

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_validator_passes()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_validator_fails()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.FullChapterAvailable, "Incompatible"));

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.SplitChapterIncompatible);
        }

        [Test]
        public void should_collect_existing_split_files_from_all_chapters()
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
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Callback<RemoteWork, List<WorkFile>>((_, files) => filesPassedToValidator = files)
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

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
            _remoteWork.Works = [chapter];

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetSeriesWorks(5))
                .Returns(seriesWorks);

            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Accept());

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(part.Id))
                .Returns([partFile]);

            var result = Subject.IsSatisfiedBy(_remoteWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.SplitChapterPartsExist);
        }

        [Test]
        public void should_ignore_split_files_of_another_series()
        {
            _remoteWork.Works = [new Work { Id = 10, SeriesId = 5 }];
            var own = new WorkFile { Id = 100, SeriesId = 5 };
            var other = new WorkFile { Id = 200, SeriesId = 6 };
            List<WorkFile> filesPassedToValidator = null;

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(10))
                .Returns([own, other]);
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Callback<RemoteWork, List<WorkFile>>((_, files) => filesPassedToValidator = files)
                .Returns(SplitChapterValidationResult.Accept());

            Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            filesPassedToValidator.Should().Equal(own);
        }

        [Test]
        public void should_not_reject_split_when_parts_are_held_by_another_series()
        {
            var chapter = new Work { Id = 1, SeriesId = 5, Kind = WorkKind.Chapter };
            var part = new Work { Id = 2, SeriesId = 5, Kind = WorkKind.PartialChapter };
            var seriesWorks = new SeriesWorks { Works = [chapter, part] };
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part.Id });
            _remoteWork.Works = [chapter];

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetSeriesWorks(5))
                .Returns(seriesWorks);
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteWork>(), It.IsAny<List<WorkFile>>()))
                .Returns(SplitChapterValidationResult.Accept());
            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(part.Id))
                .Returns([new WorkFile { Id = 20, SeriesId = 6 }]);

            var result = Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }
    }
}
