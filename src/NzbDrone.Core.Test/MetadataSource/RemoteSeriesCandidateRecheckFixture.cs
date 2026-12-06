using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class RemoteSeriesCandidateRecheckFixture : CoreTest<RemoteSeriesCandidateService>
    {
        private LocalSeriesGroup _group;

        [SetUp]
        public void Setup()
        {
            _group = new LocalSeriesGroup("/unsorted/x", new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = "/unsorted/x/scan_xyz.cbz" } });

            Mocker.SetConstant<ISeriesIdentificationService>(Mocker.Resolve<SeriesIdentificationService>());
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title", Year = 2012 } });
        }

        [Test]
        public void should_search_again_with_evidence_rechecked_by_consumers()
        {
            Mocker.GetMock<IEvidenceConsumerService>()
                  .SetupSequence(s => s.Recheck(_group, EvidencePurpose.Browse))
                  .Returns(() =>
                  {
                      _group.Files[0] = new LocalWorkEvidence { Path = _group.Files[0].Path, SeriesTitle = "Series Title", Sources = EvidenceSources.Tags };
                      return true;
                  })
                  .Returns(false);

            Subject.Identify(_group, Language.English, null);

            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()), Times.Once());
        }

        [Test]
        public void should_not_identify_again_when_recheck_changed_nothing()
        {
            Subject.Identify(_group, Language.English, null);

            Mocker.GetMock<IEvidenceConsumerService>().Verify(s => s.Recheck(_group, EvidencePurpose.Browse), Times.Once());
        }
    }
}
