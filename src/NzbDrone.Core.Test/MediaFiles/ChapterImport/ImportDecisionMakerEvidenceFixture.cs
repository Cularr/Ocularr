using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ImportDecisionMakerEvidenceFixture : CoreTest<ImportDecisionMaker>
    {
        private readonly string _file = @"C:\Downloads\Series Title\Series Title 001.cbz".AsOsAgnostic();
        private Series _series;
        private LocalWorkEvidence _evidence;
        private LocalWorkEvidence _augmented;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title", Path = @"C:\Comics\Series Title".AsOsAgnostic() };
            _evidence = new LocalWorkEvidence { Path = _file };
            _augmented = null;

            Mocker.SetConstant<IEnumerable<IImportDecisionEngineSpecification>>(new List<IImportDecisionEngineSpecification>());
            Mocker.SetConstant<ISplitChapterGroupingService>(Mocker.Resolve<SplitChapterGroupingService>());
            Mocker.GetMock<IEvidenceReader>().Setup(s => s.IsCurrent(_evidence)).Returns(true);
            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((localWork, _) => _augmented = localWork.Evidence);
        }

        private List<ImportDecision> Decide(Dictionary<string, LocalWorkEvidence> evidence)
        {
            return Subject.GetImportDecisions(new List<string> { _file }, _series, null, null, null, true, false, evidence);
        }

        [Test]
        public void should_attach_identification_evidence_before_augmenting()
        {
            var decisions = Decide(new Dictionary<string, LocalWorkEvidence> { { _file, _evidence } });

            _augmented.Should().BeSameAs(_evidence);
            decisions.Should().ContainSingle().Which.LocalWork.Evidence.Should().BeSameAs(_evidence);
        }

        [Test]
        public void should_not_attach_evidence_of_changed_file()
        {
            Mocker.GetMock<IEvidenceReader>().Setup(s => s.IsCurrent(_evidence)).Returns(false);

            Decide(new Dictionary<string, LocalWorkEvidence> { { _file, _evidence } });

            _augmented.Should().BeNull();
        }

        [Test]
        public void should_not_attach_evidence_of_other_file()
        {
            Decide(new Dictionary<string, LocalWorkEvidence> { { @"C:\Downloads\Series Title\Series Title 002.cbz".AsOsAgnostic(), _evidence } });

            _augmented.Should().BeNull();
        }

        [Test]
        public void should_decide_without_evidence()
        {
            Decide(null).Should().ContainSingle();

            _augmented.Should().BeNull();
        }
    }
}
