using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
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
    public class ManualImportServiceFixture : CoreTest<ManualImportService>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Comic\Series Title".AsOsAgnostic() };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(_series.Id))
                  .Returns(_series);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new Work { Id = 10, Number = 1 } });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => l);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns(new List<ImportResult>());
        }

        private ManualImportFile GivenFile(string name)
        {
            return new ManualImportFile
            {
                Path = $@"C:\Test\Downloads\{name}".AsOsAgnostic(),
                SeriesId = _series.Id,
                ChapterIds = new List<int> { 10 },
                Quality = new QualityModel(Quality.ScanMQ)
            };
        }

        [Test]
        public void should_import_split_parts_of_a_chapter_together()
        {
            var command = new ManualImportCommand
            {
                Files = new List<ManualImportFile>
                {
                    GivenFile("Series Title v01 Ch.001.Part.1.of.2.cbz"),
                    GivenFile("Series Title v01 Ch.001.Part.2.of.2.cbz")
                }
            };

            Subject.Execute(command);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Verify(v => v.Import(It.Is<List<ImportDecision>>(d => d.Count == 2 && d.All(i => i.LocalWork.SplitChapterInfo.IsSplitChapter)), true, null, It.IsAny<ImportMode>()), Times.Once());
        }

        [Test]
        public void should_import_regular_files_one_at_a_time()
        {
            var command = new ManualImportCommand
            {
                Files = new List<ManualImportFile>
                {
                    GivenFile("Series Title v01 Ch.001.cbz"),
                    GivenFile("Series Title v01 Ch.002.cbz")
                }
            };

            Subject.Execute(command);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Verify(v => v.Import(It.Is<List<ImportDecision>>(d => d.Count == 1), true, null, It.IsAny<ImportMode>()), Times.Exactly(2));
        }
    }
}
