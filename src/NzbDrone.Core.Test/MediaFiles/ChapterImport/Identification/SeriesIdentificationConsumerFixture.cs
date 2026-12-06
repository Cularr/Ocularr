using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class SeriesIdentificationConsumerFixture : CoreTest<SeriesIdentificationService>
    {
        private readonly List<string> _paths = new() { "/downloads/Series Title v03.cbz" };
        private List<LocalWorkEvidence> _read;
        private List<LocalWorkEvidence> _consumed;
        private LocalSeriesGroup _group;

        [SetUp]
        public void Setup()
        {
            _read = new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = _paths[0], Volume = 3 } };
            _consumed = new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = _paths[0], Volume = 12 } };
            _group = new LocalSeriesGroup("key", _consumed);

            Mocker.GetMock<IEvidenceReader>().Setup(s => s.ReadForImport(_paths)).Returns(_read);
            Mocker.GetMock<IEvidenceConsumerService>().Setup(s => s.Read(_read, It.IsAny<EvidencePurpose>())).Returns(_consumed);
            Mocker.GetMock<IWorkGroupingService>().Setup(s => s.GroupFiles(_consumed)).Returns(new List<LocalSeriesGroup> { _group });
            Mocker.GetMock<ISeriesCandidateService>().Setup(s => s.GetLibraryCandidates(It.IsAny<LocalSeriesGroup>(), It.IsAny<IdentificationConfig>())).Returns(new List<CandidateSeries>());
        }

        private void Identify()
        {
            Subject.Identify(_paths, new IdentificationConfig { ForImport = true, Purpose = EvidencePurpose.NewDownload });
        }

        [Test]
        public void should_group_evidence_returned_by_consumers()
        {
            Identify();

            Mocker.GetMock<IEvidenceConsumerService>().Verify(s => s.Read(_read, EvidencePurpose.NewDownload), Times.Once());
            Mocker.GetMock<IWorkGroupingService>().Verify(s => s.GroupFiles(_consumed), Times.Once());
        }

        [Test]
        public void should_score_again_after_recheck_changed_evidence()
        {
            Mocker.GetMock<IEvidenceConsumerService>().Setup(s => s.Recheck(_group, EvidencePurpose.NewDownload)).Returns(true);

            Identify();

            Mocker.GetMock<ISeriesCandidateService>().Verify(s => s.GetLibraryCandidates(_group, It.IsAny<IdentificationConfig>()), Times.Exactly(2));
        }

        [Test]
        public void should_not_score_again_when_recheck_changed_nothing()
        {
            Identify();

            Mocker.GetMock<IEvidenceConsumerService>().Verify(s => s.Recheck(_group, EvidencePurpose.NewDownload), Times.Once());
            Mocker.GetMock<ISeriesCandidateService>().Verify(s => s.GetLibraryCandidates(_group, It.IsAny<IdentificationConfig>()), Times.Once());
        }
    }
}
