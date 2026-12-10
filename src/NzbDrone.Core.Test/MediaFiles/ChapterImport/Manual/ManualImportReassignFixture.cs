using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Manual
{
    [TestFixture]
    public class ManualImportReassignFixture : CoreTest<ManualImportService>
    {
        private Series _series;
        private List<string> _calls;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Comic\Series Title".AsOsAgnostic() };
            _calls = new List<string>();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(_series.Id))
                  .Returns(_series);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns<int, IEnumerable<int>>((seriesId, ids) => ids.Select(id => new Work { Id = id, SeriesId = seriesId }).ToList());

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => l);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Callback(() => _calls.Add("Import"))
                  .Returns(new List<ImportResult>());

            Mocker.GetMock<IWorkFileEditionService>()
                  .Setup(s => s.Reassign(It.IsAny<List<ManualImportFile>>()))
                  .Callback(() => _calls.Add("Reassign"))
                  .Returns(new List<ManualImportFile>());
        }

        private ManualImportCommand GivenSwap()
        {
            return new ManualImportCommand
            {
                Files = new List<ManualImportFile>
                {
                    GivenTrackedFile(1, "Series Title v01.cbz", 20),
                    GivenTrackedFile(2, "Series Title v01 (Other).cbz", 10)
                }
            };
        }

        private ManualImportFile GivenTrackedFile(int workFileId, string name, int workId)
        {
            return new ManualImportFile
            {
                Path = $@"C:\Test\Comic\Series Title\{name}".AsOsAgnostic(),
                SeriesId = _series.Id,
                WorkFileId = workFileId,
                WorkIds = new List<int> { workId },
                Quality = new QualityModel(Quality.ScanMQ)
            };
        }

        [Test]
        public void should_reassign_all_files_before_importing_them()
        {
            var command = GivenSwap();

            Subject.Execute(command);

            Mocker.GetMock<IWorkFileEditionService>()
                  .Verify(s => s.Reassign(command.Files), Times.Once());

            _calls.Should().Equal("Reassign", "Import", "Import");
        }

        [Test]
        public void should_skip_only_the_refused_file()
        {
            var command = GivenSwap();

            Mocker.GetMock<IWorkFileEditionService>()
                  .Setup(s => s.Reassign(It.IsAny<List<ManualImportFile>>()))
                  .Returns(new List<ManualImportFile> { command.Files[0] });

            Subject.Execute(command);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Verify(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()), Times.Once());

            Mocker.GetMock<IImportApprovedChapters>()
                  .Verify(s => s.Import(It.Is<List<ImportDecision>>(d => d.Single().LocalWork.Path == command.Files[1].Path), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()), Times.Once());
        }

        [Test]
        public void should_keep_unpacked_refused_file_for_review()
        {
            var command = GivenSwap();

            Mocker.GetMock<IWorkFileEditionService>()
                  .Setup(s => s.Reassign(It.IsAny<List<ManualImportFile>>()))
                  .Returns(new List<ManualImportFile> { command.Files[0] });

            Subject.Execute(command);

            Mocker.GetMock<IArchivePackExtractor>()
                  .Verify(s => s.CleanupReviews(It.Is<IEnumerable<string>>(p => p.Single() == command.Files[1].Path)), Times.Once());
        }
    }
}
