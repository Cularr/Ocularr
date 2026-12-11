using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ChapterBatchImporterFixture : CoreTest<ChapterBatchImporter>
    {
        private readonly Series _series = new Series { Id = 1, Title = "Series Title" };
        private List<ImportDecision> _imported;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IChapterPartGroupingService>(new ChapterPartGroupingService(TestLogger));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, null, null, It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns<List<string>, Series, DownloadClientItem, ParsedWorkInfo, ParsedWorkInfo, bool, bool, IReadOnlyDictionary<string, LocalWorkEvidence>>((files, series, _, _, _, _, _, _) => files.Select(f => Part(f, series)).ToList());

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Callback<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => _imported = d)
                  .Returns(new List<ImportResult>());
        }

        private static ImportDecision Part(string path, Series series)
        {
            var localWork = new LocalWork { Path = path, Series = series, FileChapterInfo = Parser.Parser.ParseTitle(System.IO.Path.GetFileNameWithoutExtension(path)) };

            return new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.ChapterPartDuplicate, "duplicate"));
        }

        [Test]
        public void should_approve_complete_chapter_part_replacement_spread_over_folders()
        {
            var batches = new[] { 1, 2 }.Select(p => new ChapterImportBatch(null, new List<string> { $@"C:\Comics\Series Title\Part {p}\Series Title v03 Ch.115.Part.{p}.of.2.cbz".AsOsAgnostic() }));

            Subject.Import(batches, ImportMode.Auto, _series, null, null, null);

            _imported.Should().HaveCount(2);
            _imported.Should().OnlyContain(d => d.Approved);
        }

        [Test]
        public void should_carry_grabbed_language_of_untagged_download_into_import()
        {
            var file = @"C:\Comics\Series Title\Series Title v01.cbz".AsOsAgnostic();
            var item = new DownloadClientItem { DownloadId = "download", Title = "Series Title v01 (Digital) (Group Name)" };
            Mocker.GetMock<IHistoryService>().Setup(s => s.Find("download", WorkHistoryEventType.Grabbed)).Returns(new List<WorkHistory> { new WorkHistory { Languages = new List<Language> { Language.English } } });
            Mocker.SetConstant<IDownloadTitleParser>(Mocker.Resolve<DownloadTitleParser>());
            Mocker.GetMock<IImportApprovedChapters>().Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, item, ImportMode.Auto)).Returns(new List<ImportResult>());

            Subject.Import(new[] { new ChapterImportBatch(null, new List<string> { file }) }, ImportMode.Auto, _series, item, null, null);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, item, It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == Language.English), null, true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_hand_evidence_to_decisions()
        {
            var file = @"C:\Comics\Series Title\Series Title v03 Ch.115.cbz".AsOsAgnostic();
            var evidence = new Dictionary<string, LocalWorkEvidence> { { file, new LocalWorkEvidence { Path = file } } };

            Subject.Import(new[] { new ChapterImportBatch(null, new List<string> { file }) }, ImportMode.Auto, _series, null, null, evidence);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, null, null, null, true, true, It.Is<IReadOnlyDictionary<string, LocalWorkEvidence>>(e => e[file] == evidence[file])), Times.Once());
        }

        [Test]
        public void should_identify_pack_members_of_identified_import_without_series_match()
        {
            var pack = @"C:\Comics\Series Title\Series Title v01-v02.zip".AsOsAgnostic();
            var member = @"C:\Temp\unpack\Series Title v01.cbz".AsOsAgnostic();
            var extraction = new ArchivePackExtraction { PackPath = pack, StagingFolder = @"C:\Temp\unpack".AsOsAgnostic() };
            extraction.Files.Add(member);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.IsPack(pack)).Returns(true);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.Extract(pack)).Returns(extraction);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>())).Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<ISeriesIdentificationService>().Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>())).Returns(new List<LocalSeriesGroup>());

            Subject.Import(new[] { new ChapterImportBatch(null, new List<string> { pack }) }, ImportMode.Auto, _series, null, null, new Dictionary<string, LocalWorkEvidence> { { pack, new LocalWorkEvidence { Path = pack } } });

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.Is<List<string>>(l => l.Contains(member)), It.IsAny<IdentificationConfig>()), Times.Once());
        }

        [Test]
        public void should_not_identify_pack_members_of_import_without_identification()
        {
            var pack = @"C:\Comics\Series Title\Series Title v01-v02.zip".AsOsAgnostic();
            var extraction = new ArchivePackExtraction { PackPath = pack, StagingFolder = @"C:\Temp\unpack".AsOsAgnostic() };
            extraction.Files.Add(@"C:\Temp\unpack\Series Title v01.cbz".AsOsAgnostic());
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.IsPack(pack)).Returns(true);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.Extract(pack)).Returns(extraction);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>())).Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());

            Subject.Import(new[] { new ChapterImportBatch(null, new List<string> { pack }) }, ImportMode.Auto, _series, null, null, null);

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()), Times.Never());
        }
    }
}
