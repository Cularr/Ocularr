using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class GrabbedSeriesTagsSpecificationFixture : CoreTest<GrabbedSeriesTagsSpecification>
    {
        private LocalWork _localWork;
        private LocalWorkEvidence _evidence;
        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IDownloadSeriesResolver>(Mocker.Resolve<DownloadSeriesResolver>());

            _localWork = new LocalWork { Path = "/downloads/Series Title/Series Title 001.cbz", Series = new Series { Id = 1, Title = "Series Title" } };
            _evidence = new LocalWorkEvidence { Path = _localWork.Path };
            _downloadClientItem = new DownloadClientItem { DownloadId = "abc", Title = "Series Title" };

            Mocker.GetMock<IEvidenceReader>().Setup(s => s.Read(_localWork.Path)).Returns(_evidence);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find("abc", WorkHistoryEventType.Grabbed))
                  .Returns(new List<WorkHistory> { new WorkHistory { EventType = WorkHistoryEventType.Grabbed } });
        }

        private void GivenConflict(string conflict)
        {
            Mocker.GetMock<ISeriesIdentificationService>().Setup(s => s.FindTagConflict(_evidence, _localWork.Series)).Returns(conflict);
        }

        [Test]
        public void should_reject_grabbed_file_whose_tags_name_other_series()
        {
            GivenConflict("Tags say series Other Series, grabbed for Series Title");

            var decision = Subject.IsSatisfiedBy(_localWork, _downloadClientItem);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.SeriesTagMismatch);
            decision.Message.Should().Be("Tags say series Other Series, grabbed for Series Title");
        }

        [Test]
        public void should_accept_grabbed_file_whose_tags_match()
        {
            GivenConflict(null);

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_check_tags_without_grab()
        {
            GivenConflict("Tags say series Other Series, grabbed for Series Title");
            Mocker.GetMock<IHistoryService>().Setup(s => s.Find("abc", WorkHistoryEventType.Grabbed)).Returns(new List<WorkHistory>());

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeTrue();
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_check_evidence_attached_to_file_without_reading_again()
        {
            GivenConflict("Tags say series Other Series, grabbed for Series Title");
            _localWork.Evidence = _evidence;
            Mocker.GetMock<IEvidenceReader>().Setup(s => s.Read(_localWork.Path)).Returns(new LocalWorkEvidence { Path = _localWork.Path });

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeFalse();

            Mocker.GetMock<IEvidenceReader>().Verify(s => s.Read(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_read_evidence_once_when_none_attached()
        {
            GivenConflict("Tags say series Other Series, grabbed for Series Title");

            Subject.IsSatisfiedBy(_localWork, _downloadClientItem).Accepted.Should().BeFalse();

            Mocker.GetMock<IEvidenceReader>().Verify(s => s.Read(_localWork.Path), Times.Once());
        }
    }
}
