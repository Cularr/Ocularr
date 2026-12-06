using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UnsortedFilesImportServiceFixture : CoreTest<UnsortedFilesImportService>
    {
        private readonly string _unsorted = @"C:\Comics\.unsorted".AsOsAgnostic();
        private Series _series;
        private List<ImportDecision> _imported;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title", Path = @"C:\Comics\Series Title".AsOsAgnostic() };
            _imported = null;

            Mocker.GivenPdfReader();
            Mocker.SetConstant<IImportFileCheck>(Mocker.Resolve<ImportFileCheck>());
            Mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(TestLogger));
            Mocker.SetConstant<IChapterBatchImporter>(Mocker.Resolve<ChapterBatchImporter>());

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns<List<string>, Series, DownloadClientItem, ParsedWorkInfo, ParsedWorkInfo, bool, bool, IReadOnlyDictionary<string, LocalWorkEvidence>>((files, series, _, _, _, _, _, _) => files.Select(f => new ImportDecision(new LocalWork { Path = f, Series = series })).ToList());
            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Callback<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => _imported = d)
                  .Returns<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => d.Where(i => i.Approved).Select(i => new ImportResult(i)).ToList());
            Mocker.GetMock<IUnsortedUpgradeSpecification>()
                  .Setup(s => s.IsSatisfiedBy(It.IsAny<LocalWork>()))
                  .Returns(ImportSpecDecision.Accept());
        }

        private string Unsorted(string relative)
        {
            return Path.Combine(_unsorted, relative.AsOsAgnostic());
        }

        [Test]
        public void should_decide_listed_files_together()
        {
            var first = Unsorted("Series Title 001 Part 1.cbz");
            var second = Unsorted("Series Title 001 Part 2.cbz");

            Subject.ProcessFiles(new List<string> { first, second }, ImportMode.Move, _series, null);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { first, second })), _series, null, null, null, true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_apply_unsorted_upgrade_rule_to_pack_members()
        {
            var pack = Unsorted("Series Title v01-02.zip");
            var staged = @"C:\Temp\ocularr_unpack\pack\Series Title v01.cbz".AsOsAgnostic();
            var extraction = new ArchivePackExtraction { PackPath = pack, StagingFolder = Path.GetDirectoryName(staged) };
            extraction.Files.Add(staged);

            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.IsPack(pack)).Returns(true);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.Extract(pack)).Returns(extraction);
            Mocker.GetMock<IUnsortedUpgradeSpecification>()
                  .Setup(s => s.IsSatisfiedBy(It.Is<LocalWork>(l => l.Path == staged)))
                  .Returns(ImportSpecDecision.Reject(ImportRejectionReason.NotQualityUpgrade, "Not an upgrade"));

            Subject.ProcessFiles(new List<string> { pack }, ImportMode.Move, _series, null);

            _imported.Should().ContainSingle().Which.Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.NotQualityUpgrade);
        }

        [Test]
        public void should_parse_each_parent_folder_and_import_together()
        {
            var first = Unsorted(@"Series Title v01 (Digital) (danke-Empire)\Series Title 001.cbz");
            var second = Unsorted(@"Series Title v01 (Digital) (other)\Series Title 002.cbz");

            Subject.ProcessFiles(new List<string> { first, second }, ImportMode.Move, _series, null);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.Is<List<string>>(l => l.Single() == first), _series, null, null, It.Is<ParsedWorkInfo>(i => i.ReleaseGroup == "danke-Empire"), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
            Mocker.GetMock<IImportApprovedChapters>().Verify(s => s.Import(It.Is<List<ImportDecision>>(d => d.Count == 2), true, null, ImportMode.Move), Times.Once());
        }

        [Test]
        public void should_not_import_locked_comic_folder()
        {
            var folder = Unsorted(@"Series Title 001");

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(folder)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(folder)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(folder, true)).Returns(new[] { Path.Combine(folder, "001.jpg"), Path.Combine(folder, "002.jpg") });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.IsFileLocked(It.IsAny<string>())).Returns(true);

            Subject.ProcessFiles(new List<string> { folder }, ImportMode.Move, _series, null);

            _imported.Should().BeNull();
        }

        [Test]
        public void should_not_count_pdf_kept_open_by_scan_as_locked()
        {
            var path = GetTempFilePath() + ".pdf";
            File.WriteAllBytes(path, TestBooks.Pdf("/Title (Series Title)", null));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns(() => new FileStream(path, FileMode.Open, FileAccess.Read));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.IsFileLocked(path)).Returns<string>(IsLocked);

            using (Mocker.Resolve<IComicPdfReader>().KeepOpen())
            {
                Mocker.Resolve<IComicPdfReader>().Read(path, false);

                Subject.ProcessFiles(new List<string> { path }, ImportMode.Move, _series, null);
            }

            _imported.Should().ContainSingle(d => d.LocalWork.Path == path);
        }

        private static bool IsLocked(string path)
        {
            try
            {
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    return false;
                }
            }
            catch (IOException)
            {
                return true;
            }
        }

        [Test]
        public void should_remove_only_emptied_unsorted_folders()
        {
            var emptied = Unsorted(@"Series Title v01\Series Title 001.cbz");
            var kept = Unsorted(@"Series Title v02\Series Title 002.cbz");

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(Path.GetDirectoryName(emptied), true)).Returns(new string[0]);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(Path.GetDirectoryName(kept), true)).Returns(new[] { kept });

            Subject.ProcessFiles(new List<string> { emptied, kept }, ImportMode.Move, _series, null);

            Mocker.GetMock<IDiskProvider>().Verify(s => s.DeleteFolder(Path.GetDirectoryName(emptied), true), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(s => s.DeleteFolder(Path.GetDirectoryName(kept), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IDiskProvider>().Verify(s => s.DeleteFolder(_unsorted, It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_hand_identification_evidence_to_decisions()
        {
            var file = Unsorted(@"Series Title\Series Title 001.cbz");
            var evidence = new Dictionary<string, LocalWorkEvidence> { { file, new LocalWorkEvidence { Path = file } } };

            Subject.ProcessFiles(new List<string> { file }, ImportMode.Move, _series, evidence);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, null, null, It.IsAny<ParsedWorkInfo>(), true, true, evidence), Times.Once());
        }
    }
}
