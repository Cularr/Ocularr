using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ScanImportDecisionMakerFixture : CoreTest<ScanImportDecisionMaker>
    {
        private Series _series;
        private List<string> _files;
        private List<ImportDecision> _scanned;
        private List<ImportDecision> _unsorted;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                .With(s => s.Id = 1)
                .With(s => s.Path = @"C:\Test\Series\Series Title".AsOsAgnostic())
                .With(s => s.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.All })
                .Build();

            _files = new List<string> { @"C:\Test\Series\Series Title\Series Title v01.cbz".AsOsAgnostic() };
            _scanned = new List<ImportDecision> { new(new LocalWork { Path = _files[0] }) };
            _unsorted = new List<ImportDecision> { new(new LocalWork { Path = @"C:\Test\Series\.unsorted\Series Title v02.cbz".AsOsAgnostic() }) };

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(_files, _series, false))
                  .Returns(() => _scanned);

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                  .Returns(@"C:\Test\Series".AsOsAgnostic());

            Mocker.GetMock<IUnsortedFileResolver>()
                  .Setup(s => s.GetImportDecisions(_series, It.IsAny<string>(), It.IsAny<IEnumerable<string>>()))
                  .Returns(() => _unsorted);
        }

        [Test]
        public void should_not_select_edition_before_import_when_importing_into_matching_edition()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EditionImportMode).Returns(EditionImportMode.MatchingEdition);

            Subject.GetImportDecisions(_files, _series);

            Mocker.GetMock<IEditionSelectionService>().Verify(s => s.SelectFromDisk(It.IsAny<Series>(), It.IsAny<List<LocalWork>>()), Times.Never());
        }

        [Test]
        public void should_not_select_edition_for_existing_series()
        {
            _series.AddOptions = null;

            Subject.GetImportDecisions(_files, _series).Should().BeSameAs(_scanned);

            Mocker.GetMock<IEditionSelectionService>().Verify(s => s.SelectFromDisk(It.IsAny<Series>(), It.IsAny<List<LocalWork>>()), Times.Never());
        }

        [Test]
        public void should_select_edition_before_import_and_rebuild_decisions_when_it_changes()
        {
            Mocker.GetMock<IEditionSelectionService>()
                  .Setup(s => s.SelectFromDisk(_series, It.IsAny<List<LocalWork>>()))
                  .Returns(true);

            Subject.GetImportDecisions(_files, _series);

            Mocker.GetMock<IEditionSelectionService>().Verify(s => s.SelectFromDisk(_series, It.Is<List<LocalWork>>(l => l.Single() == _scanned[0].LocalWork)), Times.Once());
            Mocker.GetMock<IMakeImportDecision>().Verify(s => s.GetImportDecisions(_files, _series, false), Times.Exactly(2));
        }

        [Test]
        public void should_not_rebuild_decisions_when_selection_stays()
        {
            Subject.GetImportDecisions(_files, _series);

            Mocker.GetMock<IMakeImportDecision>().Verify(s => s.GetImportDecisions(_files, _series, false), Times.Once());
        }

        [Test]
        public void should_count_unsorted_files_of_new_series_with_scanned_files()
        {
            _series.AddOptions.UnsortedFiles = new List<string> { "Series Title v02.cbz" };

            Subject.GetImportDecisions(_files, _series);

            Mocker.GetMock<IEditionSelectionService>().Verify(s => s.SelectFromDisk(_series, It.Is<List<LocalWork>>(l => l.Count == 2 && l.Contains(_unsorted[0].LocalWork))), Times.Once());
        }

        [Test]
        public void should_select_edition_from_unsorted_files_alone()
        {
            _scanned = new List<ImportDecision>();
            _series.AddOptions.UnsortedFiles = new List<string> { "Series Title v02.cbz" };

            Subject.GetImportDecisions(_files, _series);

            Mocker.GetMock<IEditionSelectionService>().Verify(s => s.SelectFromDisk(_series, It.Is<List<LocalWork>>(l => l.Single() == _unsorted[0].LocalWork)), Times.Once());
        }
    }
}
