using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SplitChapterSpecificationFixture : CoreTest<SplitChapterSpecification>
    {
        private RemoteChapter _remoteChapter;

        [SetUp]
        public void Setup()
        {
            _remoteChapter = new RemoteChapter
            {
                ParsedChapterInfo = new ParsedChapterInfo
                {
                    IsSplitChapter = true,
                    SplitPart = 2,
                    ReleaseGroup = "TestGroup",
                    ChapterNumbers = [10]
                },
                Release = new ReleaseInfo(),
                Chapters = [new Comic.Chapter { Id = 1 }]
            };

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetSplitFilesForChapter(It.IsAny<int>()))
                .Returns([]);
        }

        [Test]
        public void should_accept_non_split_chapter()
        {
            _remoteChapter.ParsedChapterInfo.IsSplitChapter = false;

            var result = Subject.IsSatisfiedBy(_remoteChapter, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_validator_passes()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteChapter>(), It.IsAny<List<ChapterFile>>()))
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_remoteChapter, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_validator_fails()
        {
            Mocker.GetMock<ISplitChapterValidator>()
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteChapter>(), It.IsAny<List<ChapterFile>>()))
                .Returns(SplitChapterValidationResult.Reject(SplitChapterValidationReason.FullChapterAvailable, "Incompatible"));

            var result = Subject.IsSatisfiedBy(_remoteChapter, new ReleaseDecisionInformation());

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.SplitChapterIncompatible);
        }

        [Test]
        public void should_collect_existing_split_files_from_all_chapters()
        {
            _remoteChapter.Chapters =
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
                .Setup(v => v.ValidateForDownload(It.IsAny<RemoteChapter>(), It.IsAny<List<ChapterFile>>()))
                .Callback<RemoteChapter, List<ChapterFile>>((_, files) => filesPassedToValidator = files)
                .Returns(SplitChapterValidationResult.Accept());

            var result = Subject.IsSatisfiedBy(_remoteChapter, new ReleaseDecisionInformation());

            result.Accepted.Should().BeTrue();
            filesPassedToValidator.Should().NotBeNull();
            filesPassedToValidator.Should().HaveCount(2);
            filesPassedToValidator.Should().Contain(chapter10Files[0]);
            filesPassedToValidator.Should().Contain(chapter20Files[0]);
        }
    }
}
