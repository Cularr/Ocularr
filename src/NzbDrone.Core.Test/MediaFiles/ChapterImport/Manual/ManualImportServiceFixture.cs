using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Manual
{
    [TestFixture]
    public partial class ManualImportServiceFixture : CoreTest<ManualImportService>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IManualImportSeriesResolver>(Mocker.Resolve<ManualImportSeriesResolver>());

            _series = new Series { Id = 1, Path = @"C:\Test\Comic\Series Title".AsOsAgnostic() };

            Mocker.GetMock<IWorkFileEditionService>()
                  .Setup(s => s.Reassign(It.IsAny<List<ManualImportFile>>()))
                  .Returns(new List<ManualImportFile>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(_series.Id))
                  .Returns(_series);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new Work { Id = 10, Number = 1 } });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => l);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns(new List<ImportResult>());

            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup>());
        }

        private ManualImportFile GivenFile(string name)
        {
            return new ManualImportFile
            {
                Path = $@"C:\Test\Downloads\{name}".AsOsAgnostic(),
                SeriesId = _series.Id,
                WorkIds = new List<int> { 10 },
                Quality = new QualityModel(Quality.ScanMQ)
            };
        }

        private List<Language> GivenReprocessedLanguages(string path, int? volumeNumber, List<int> workIds)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            return Subject.ReprocessItem(path.AsOsAgnostic(), null, _series.Id, volumeNumber, workIds, null, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown).Languages;
        }

        private string GivenReprocessedReleaseGroup(bool selectChapter, string releaseGroup)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            return Subject.ReprocessItem(@"C:\Test\Downloads\Series Title v01 (Digital) (1r0n).cbz".AsOsAgnostic(), null, _series.Id, selectChapter ? null : 1, selectChapter ? new List<int> { 10 } : new List<int>(), releaseGroup, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown).ReleaseGroup;
        }

        [TestCase(1, 1, false)]
        [TestCase(1, null, true)]
        [TestCase(2, null, false)]
        public void should_remap_parsed_quality_of_upscaled_file(int seriesId, int? volumeNumber, bool selectChapter)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            var path = @"C:\Test\Downloads\Unknown Alias v01 Digital HQ Upscaled.cbz".AsOsAgnostic();
            var item = Subject.ReprocessItem(path, null, seriesId, volumeNumber, selectChapter ? new List<int> { 10 } : new List<int>(), null, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown);

            item.Quality.Quality.Should().Be(Quality.WebRipHQ);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_keep_cleared_release_group_when_reprocessing(bool selectChapter)
        {
            GivenReprocessedReleaseGroup(selectChapter, string.Empty).Should().BeEmpty();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_parse_release_group_when_reprocessing_without_one(bool selectChapter)
        {
            GivenReprocessedReleaseGroup(selectChapter, null).Should().Be("1r0n");
        }

        [Test]
        public void should_parse_language_from_release_file_name_when_reprocessing_chapters()
        {
            GivenReprocessedLanguages(@"C:\Test\Downloads\Japanese Comics\Series Title v01 (Digital) (1r0n).cbz", null, new List<int> { 10 }).Should().Equal(Language.English);
        }

        [Test]
        public void should_parse_language_from_release_file_name_when_reprocessing_volume()
        {
            GivenReprocessedLanguages(@"C:\Test\Downloads\Japanese Comics\Series Title v01 (Digital) (1r0n).cbz", 1, new List<int>()).Should().Equal(Language.English);
        }

        [Test]
        public void should_get_files_of_volume_by_work_id()
        {
            var volumeWorks = new List<Work> { new Work { Id = 30, Kind = WorkKind.Volume, NumberLabel = "Special" }, new Work { Id = 31, Kind = WorkKind.Chapter } };
            var file = new WorkFile { Id = 5, SeriesId = _series.Id, RelativePath = "Special.cbz", Path = "Special.cbz", Works = volumeWorks, Quality = new QualityModel(Quality.ScanMQ), Languages = new List<Language>() };

            Mocker.GetMock<IWorkService>().Setup(s => s.GetVolumeWorks(_series.Id, 30)).Returns(volumeWorks);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 30, 31 })))).Returns(new List<WorkFile> { file });

            Subject.GetMediaFiles(_series.Id, 30).Select(i => i.WorkFileId).Should().Equal(5);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.GetFilesBySeries(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_list_files_on_counterparts_of_other_volumes_of_listed_pack()
        {
            var volume = new Work { Id = 30, Kind = WorkKind.Volume, Number = 1 };
            var packVolumes = new List<Work> { new Work { Id = 40, Kind = WorkKind.Volume, Number = 1 }, new Work { Id = 41, Kind = WorkKind.Volume, Number = 2 } };
            var counterpart = new Work { Id = 32, Kind = WorkKind.Volume, Number = 2 };
            var pack = new WorkFile { Id = 5, SeriesId = _series.Id, RelativePath = "Pack.cbz", Path = "Pack.cbz", Works = packVolumes, Quality = new QualityModel(Quality.ScanMQ), Languages = new List<Language>() };
            var single = new WorkFile { Id = 6, SeriesId = _series.Id, RelativePath = "Single.cbz", Path = "Single.cbz", Works = new List<Work> { counterpart }, Quality = new QualityModel(Quality.ScanMQ), Languages = new List<Language>() };

            Mocker.GetMock<IWorkService>().Setup(s => s.GetVolumeWorks(_series.Id, It.IsAny<int>())).Returns(new List<Work>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetVolumeWorks(_series.Id, 30)).Returns(new List<Work> { volume, packVolumes[0] });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetVolumeWorks(_series.Id, 41)).Returns(new List<Work> { packVolumes[1], counterpart });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>())).Returns(new List<WorkFile>());
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.Is<List<int>>(ids => ids.Contains(30)))).Returns(new List<WorkFile> { pack });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.Is<List<int>>(ids => ids.Contains(41)))).Returns(new List<WorkFile> { pack, single });

            Subject.GetMediaFiles(_series.Id, 30).Select(i => i.WorkFileId).Should().Equal(5, 6);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_not_list_files_of_another_series(bool year)
        {
            var works = new List<Work> { new Work { Id = 31, Kind = WorkKind.Chapter } };
            var own = new WorkFile { Id = 5, SeriesId = _series.Id, RelativePath = "Own.cbz", Path = "Own.cbz", Works = works, Quality = new QualityModel(Quality.ScanMQ), Languages = new List<Language>() };
            var other = new WorkFile { Id = 6, SeriesId = _series.Id + 1, RelativePath = "Other.cbz", Path = "Other.cbz", Works = works, Quality = new QualityModel(Quality.ScanMQ), Languages = new List<Language>() };

            Mocker.GetMock<IWorkService>().Setup(s => s.GetVolumeWorks(_series.Id, 30)).Returns(works);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetYearWorks(_series.Id, 2016)).Returns(works);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>())).Returns(new List<WorkFile> { own, other });

            var items = year ? Subject.GetYearMediaFiles(_series.Id, 2016) : Subject.GetMediaFiles(_series.Id, 30);

            items.Select(i => i.WorkFileId).Should().Equal(5);
        }

        [Test]
        public void should_review_comics_inside_a_pack()
        {
            var downloads = @"C:\Test\Downloads".AsOsAgnostic();
            var pack = @"C:\Test\Downloads\Series Title v01-v02.zip".AsOsAgnostic();
            var single = @"C:\Test\Downloads\Series Title v03.cbz".AsOsAgnostic();
            var staging = @"C:\Temp\ocularr_unpack\manual-1".AsOsAgnostic();
            var inner = new[] { @"C:\Temp\ocularr_unpack\manual-1\Series Title v01.cbz".AsOsAgnostic(), @"C:\Temp\ocularr_unpack\manual-1\Series Title v02.cbz".AsOsAgnostic() };

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(downloads)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(staging)).Returns(true);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(downloads, true)).Returns(new[] { pack, single });
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(staging, true)).Returns(inner);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>())).Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.IsPack(pack)).Returns(true);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.ExtractForReview(pack)).Returns(new ArchivePackExtraction { PackPath = pack, StagingFolder = staging, Files = inner.ToList() });
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, null, null, It.IsAny<ParsedWorkInfo>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns<List<string>, Series, DownloadClientItem, ParsedWorkInfo, ParsedWorkInfo, bool, bool, IReadOnlyDictionary<string, LocalWorkEvidence>>((files, series, _, _, _, _, _, _) => files.Select(f => new ImportDecision(new LocalWork { Path = f, Series = series })).ToList());

            var items = Subject.GetMediaFiles(downloads, null, _series.Id, false);

            items.Select(i => i.Path).Should().BeEquivalentTo(inner.Append(single));
        }

        [Test]
        public void should_clean_up_reviewed_packs_after_import()
        {
            var command = new ManualImportCommand { Files = new List<ManualImportFile> { GivenFile("Series Title v01 Ch.001.cbz") } };

            Subject.Execute(command);

            Mocker.GetMock<IArchivePackExtractor>()
                  .Verify(v => v.CleanupReviews(It.Is<IEnumerable<string>>(p => p.Single() == command.Files[0].Path)), Times.Once());
        }

        [Test]
        public void should_return_chapter_part_when_reprocessing()
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            var item = Subject.ReprocessItem(@"C:\Test\Downloads\Series Title v01 Ch.001.Part.2.of.3.cbz".AsOsAgnostic(), null, _series.Id, null, new List<int> { 10 }, null, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown);

            item.IsChapterPart.Should().BeTrue();
            item.ChapterPart.Should().Be(2);
            item.ChapterPartTotal.Should().Be(3);
        }

        [Test]
        public void should_not_return_chapter_part_for_whole_chapter()
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            var item = Subject.ReprocessItem(@"C:\Test\Downloads\Series Title v01 Ch.001.cbz".AsOsAgnostic(), null, _series.Id, null, new List<int> { 10 }, null, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown);

            item.IsChapterPart.Should().BeFalse();
            item.ChapterPart.Should().BeNull();
            item.ChapterPartTotal.Should().BeNull();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_parse_quality_when_reprocessing_without_quality(bool selectChapter)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            var item = Subject.ReprocessItem(@"C:\Test\Downloads\Series Title (2021) (Digital) (Group).cbz".AsOsAgnostic(), null, _series.Id, selectChapter ? null : 1, selectChapter ? new List<int> { 10 } : new List<int>(), null, null, new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown);

            item.Quality.Quality.Source.Should().Be(QualitySource.Digital);
        }

        [Test]
        public void should_import_chapter_parts_of_a_chapter_together()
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
                  .Verify(v => v.Import(It.Is<List<ImportDecision>>(d => d.Count == 2 && d.All(i => i.LocalWork.ChapterPartInfo.IsChapterPart)), true, null, It.IsAny<ImportMode>()), Times.Once());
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

        private MemoryTarget GivenLogTarget()
        {
            var target = new MemoryTarget { Layout = "${message}" };
            var config = new LoggingConfiguration();
            config.AddRuleForAllLevels(target);

            Mocker.SetConstant(new LogFactory { Configuration = config }.GetLogger("ManualImportService"));

            return target;
        }

        [Test]
        public void should_count_only_imported_files()
        {
            var target = GivenLogTarget();
            var command = new ManualImportCommand
            {
                Files = new List<ManualImportFile>
                {
                    GivenFile("Series Title v01 Ch.001.cbz"),
                    GivenFile("Series Title v01 Ch.002.cbz")
                }
            };

            var calls = 0;

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => new List<ImportResult>
                  {
                      calls++ == 0 ? new ImportResult(d.First(), new WorkFile { SeriesId = _series.Id }) : new ImportResult(d.First(), "Rejected")
                  });

            Subject.Execute(command);

            target.Logs.Should().Contain("Manually imported 1 files");
        }

        [Test]
        public void should_not_report_import_when_nothing_was_imported()
        {
            var target = GivenLogTarget();
            var command = new ManualImportCommand { Files = new List<ManualImportFile> { GivenFile("Series Title v01 Ch.001.cbz") } };

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => new List<ImportResult> { new ImportResult(d.First(), "Rejected") });

            Subject.Execute(command);

            target.Logs.Should().NotContain(l => l.StartsWith("Manually imported"));
        }

        private void GivenTaggedReleaseGroup()
        {
            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) =>
                  {
                      l.ReleaseGroup ??= "MangaRead";
                      return l;
                  });
        }

        [Test]
        public void should_keep_tagged_release_group_when_reprocessing_without_group()
        {
            GivenTaggedReleaseGroup();
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            Subject.ReprocessItem(@"C:\Test\Downloads\Series Title v01.cbz".AsOsAgnostic(), null, _series.Id, null, new List<int> { 10 }, null, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown).ReleaseGroup.Should().Be("MangaRead");
        }

        [Test]
        public void should_keep_tagged_release_group_when_importing_without_group()
        {
            GivenTaggedReleaseGroup();

            Subject.Execute(new ManualImportCommand { Files = new List<ManualImportFile> { GivenFile("Series Title v01 Ch.001.cbz") } });

            Mocker.GetMock<IImportApprovedChapters>()
                  .Verify(v => v.Import(It.Is<List<ImportDecision>>(d => d.Single().LocalWork.ReleaseGroup == "MangaRead"), true, null, It.IsAny<ImportMode>()), Times.Once());
        }

        [Test]
        public void should_calculate_custom_formats_with_tagged_release_group_when_reprocessing()
        {
            GivenTaggedReleaseGroup();
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));

            var groups = new List<string>();
            Mocker.GetMock<ILocalWorkCustomFormatCalculationService>()
                  .Setup(s => s.UpdateChapterCustomFormats(It.IsAny<LocalWork>()))
                  .Callback<LocalWork>(l => groups.Add(l.ReleaseGroup));

            Subject.ReprocessItem(@"C:\Test\Downloads\Series Title v01.cbz".AsOsAgnostic(), null, _series.Id, null, new List<int> { 10 }, null, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.Unknown);

            groups.Should().Equal("MangaRead");
        }
    }
}
