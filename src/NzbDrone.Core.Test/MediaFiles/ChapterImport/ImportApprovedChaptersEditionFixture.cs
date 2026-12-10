using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ImportApprovedChaptersEditionFixture : CoreTest<ImportApprovedChapters>
    {
        private Series _series;
        private int _nextFileId;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                     .With(s => s.Path = @"C:\Test\Comic\Series Title".AsOsAgnostic())
                                     .Build();
            _nextFileId = 0;

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(It.IsAny<int>()))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Add(It.IsAny<WorkFile>()))
                  .Returns<WorkFile>(f =>
                  {
                      f.Id = ++_nextFileId;
                      return f;
                  });

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Setup(s => s.UpgradeWorkFile(It.IsAny<WorkFile>(), It.IsAny<LocalWork>(), It.IsAny<bool>()))
                  .Returns(new WorkFileMoveResult());

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<WorkHistory>());

            Mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(TestLogger));
        }

        private ImportDecision GivenVolumeDecision(Work volume, long size)
        {
            return new ImportDecision(new LocalWork
            {
                Series = _series,
                Works = new List<Work> { volume },
                Path = Path.Combine(_series.Path, $"Series Title v01 {volume.Id}.cbz"),
                Quality = new QualityModel(Quality.HybridMQ),
                Size = size,
                FileChapterInfo = new ParsedWorkInfo()
            });
        }

        private WorkCoverage GivenCoverage(params bool[] coveredByBatch)
        {
            return new WorkCoverage
            {
                Files = coveredByBatch.Any(c => c) ? new List<WorkFile> { new WorkFile { Id = 1, SeriesId = _series.Id } } : new List<WorkFile>(),
                Units = coveredByBatch.Select((covered, i) => new CoveredWork
                {
                    Work = new Work { Id = 100 + i, Kind = WorkKind.Chapter },
                    Files = covered ? new List<WorkFile> { new WorkFile { Id = 1, SeriesId = _series.Id } } : new List<WorkFile>()
                }).ToList()
            };
        }

        [Test]
        public void should_not_replace_other_edition_volume_imported_earlier_in_the_batch()
        {
            var englishVolume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var germanVolume = new Work { Id = 2, Kind = WorkKind.Volume, Number = 1 };
            var english = GivenVolumeDecision(englishVolume, 200);
            var german = GivenVolumeDecision(germanVolume, 100);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.Is<List<Work>>(w => w.Contains(germanVolume))))
                  .Returns(() => GivenCoverage(true, true));

            var results = Subject.Import(new List<ImportDecision> { german, english }, true);

            results.Single(r => r.ImportDecision == english).Result.Should().Be(ImportResultType.Imported);
            results.Single(r => r.ImportDecision == german).Result.Should().NotBe(ImportResultType.Imported);
            Mocker.GetMock<IUpgradeMediaFiles>().Verify(s => s.UpgradeWorkFile(It.IsAny<WorkFile>(), german.LocalWork, It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_import_multi_volume_file_when_the_batch_covers_only_one_of_its_volumes()
        {
            var englishVolume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var germanFirst = new Work { Id = 2, Kind = WorkKind.Volume, Number = 1 };
            var germanSecond = new Work { Id = 3, Kind = WorkKind.Volume, Number = 2 };
            var english = GivenVolumeDecision(englishVolume, 200);
            var german = new ImportDecision(new LocalWork
            {
                Series = _series,
                Works = new List<Work> { germanFirst, germanSecond },
                Path = Path.Combine(_series.Path, "Series Title v01-02.cbz"),
                Quality = new QualityModel(Quality.HybridMQ),
                Size = 100,
                FileChapterInfo = new ParsedWorkInfo()
            });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(() => GivenCoverage(true, true, false));

            var results = Subject.Import(new List<ImportDecision> { german, english }, true);

            results.Single(r => r.ImportDecision == german).Result.Should().Be(ImportResultType.Imported);
        }

        [Test]
        public void should_import_volume_when_the_batch_leaves_one_of_its_chapters_uncovered()
        {
            var frenchVolume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var germanVolume = new Work { Id = 2, Kind = WorkKind.Volume, Number = 1 };
            var french = GivenVolumeDecision(frenchVolume, 200);
            var german = GivenVolumeDecision(germanVolume, 100);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(() => GivenCoverage(false, true, true));

            var results = Subject.Import(new List<ImportDecision> { german, french }, true);

            results.Single(r => r.ImportDecision == german).Result.Should().Be(ImportResultType.Imported);
        }

        [Test]
        public void should_not_replace_broader_pack_imported_earlier_in_the_batch()
        {
            var englishFirst = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var englishSecond = new Work { Id = 2, Kind = WorkKind.Volume, Number = 2 };
            var germanFirst = new Work { Id = 3, Kind = WorkKind.Volume, Number = 1 };
            var germanSecond = new Work { Id = 4, Kind = WorkKind.Volume, Number = 2 };
            var english = GivenVolumeDecision(englishFirst, 200);
            english.LocalWork.Works.Add(englishSecond);
            var german = GivenVolumeDecision(germanFirst, 100);
            german.LocalWork.Works.Add(germanSecond);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(w =>
                  {
                      var coverage = GivenCoverage(true, true);
                      coverage.BlockingFiles = w.Count == 1 ? new List<WorkFile> { new WorkFile { Id = 1, SeriesId = _series.Id } } : new List<WorkFile>();
                      coverage.Files = w.Count == 1 ? new List<WorkFile>() : coverage.BlockingFiles;
                      return coverage;
                  });

            var results = Subject.Import(new List<ImportDecision> { german, english }, true);

            results.Single(r => r.ImportDecision == german).Result.Should().NotBe(ImportResultType.Imported);
        }
    }
}
