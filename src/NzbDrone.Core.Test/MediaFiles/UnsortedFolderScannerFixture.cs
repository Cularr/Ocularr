using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UnsortedFolderScannerFixture : CoreTest<UnsortedFolderScanner>
    {
        private readonly string _root = @"C:\Comics".AsOsAgnostic();
        private readonly string _unsorted = @"C:\Comics\.unsorted".AsOsAgnostic();
        private Series _series;
        private List<string> _files;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IImportSeriesMatchService>(Mocker.Resolve<ImportSeriesMatchService>());
            _series = new Series { Id = 1, Title = "Series Title", Path = @"D:\Other Root\Series Title".AsOsAgnostic() };
            _files = new List<string>();

            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns(new List<RootFolder> { new RootFolder { Path = _root } });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_root)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new[] { _unsorted, Path.Combine(_root, "Series Title") });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(It.IsAny<string>())).Returns(DateTime.UtcNow.AddHours(-1));
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_unsorted, true)).Returns(() => _files.ToArray());
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => (f ?? Array.Empty<string>()).Where(p => !p.Contains(".ignore")).ToList());
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup>());
        }

        private string GivenFile(string relative)
        {
            var path = Path.Combine(_unsorted, relative.AsOsAgnostic());
            _files.Add(path);

            return path;
        }

        private LocalSeriesGroup GivenGroup(IdentificationDecision decision, params string[] files)
        {
            var group = new LocalSeriesGroup("key", files.Select(f => new LocalWorkEvidence { Path = f }).ToList())
            {
                Candidate = decision == IdentificationDecision.Unknown ? null : new CandidateSeries(_series),
                Distance = new Distance(),
                Decision = decision
            };

            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup> { group });

            return group;
        }

        [Test]
        public void should_move_library_match_into_its_series_folder()
        {
            var file = GivenFile("Series Title 001.cbz");
            GivenGroup(IdentificationDecision.Automatic, file);

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(new List<string> { file }, ImportMode.Move, _series, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_hand_identification_evidence_to_import()
        {
            var file = GivenFile("Series Title 001.cbz");
            var group = GivenGroup(IdentificationDecision.Automatic, file);

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>()
                  .Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), ImportMode.Move, _series, It.Is<IReadOnlyDictionary<string, LocalWorkEvidence>>(e => e[file] == group.Files[0])), Times.Once());
        }

        [Test]
        public void should_identify_unsorted_files_as_existing_files()
        {
            GivenGroup(IdentificationDecision.Automatic, GivenFile("Series Title 001.cbz"));

            Subject.ScanAll();

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.Is<IdentificationConfig>(c => c.Purpose == EvidencePurpose.ExistingFile)), Times.Once());
        }

        [Test]
        public void should_import_whole_group_without_folder_cleanup()
        {
            var first = GivenFile(@"Series Title\Series Title 001.cbz");
            var second = GivenFile(@"Series Title\Series Title 002.cbz");
            GivenGroup(IdentificationDecision.Automatic, first, second);

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(new List<string> { first, second }, ImportMode.Move, _series, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
            Mocker.GetMock<IDownloadedChaptersImportService>().Verify(s => s.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), null), Times.Never());
        }

        [Test]
        public void should_leave_locked_files_out_before_reading_them()
        {
            var locked = GivenFile("Series Title 001.pdf");
            var free = GivenFile("Series Title 002.pdf");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.IsFileLocked(locked)).Returns(true);

            Subject.ScanAll();

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(new List<string> { free }, It.IsAny<IdentificationConfig>()), Times.Once());
        }

        [Test]
        public void should_import_chapter_parts_in_separate_folders_together()
        {
            var first = GivenFile(@"Series Title 001 Part 1\Series Title 001 Part 1.cbz");
            var second = GivenFile(@"Series Title 001 Part 2\Series Title 001 Part 2.cbz");
            GivenGroup(IdentificationDecision.Automatic, first, second);

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(new List<string> { first, second }, ImportMode.Move, _series, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_keep_pdfs_open_from_identification_to_import()
        {
            var session = new Mock<IDisposable>();
            GivenGroup(IdentificationDecision.Automatic, GivenFile("Series Title 001.pdf"));

            Mocker.GetMock<IComicPdfReader>().Setup(s => s.KeepOpen()).Returns(session.Object);
            Mocker.GetMock<IUnsortedFilesImportService>()
                  .Setup(s => s.ProcessFiles(It.IsAny<List<string>>(), ImportMode.Move, _series, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Callback(() => session.Verify(d => d.Dispose(), Times.Never()));

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), ImportMode.Move, _series, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
            session.Verify(d => d.Dispose(), Times.Once());
        }

        [Test]
        public void should_process_files_of_shared_subfolder_together()
        {
            var seriestitle = GivenFile(@"Mixed\Series Title 001 Part 1.cbz");
            var part = GivenFile(@"Mixed\Series Title 001 Part 2.cbz");
            GivenFile(@"Mixed\Other Series 001.cbz");
            GivenGroup(IdentificationDecision.Automatic, seriestitle, part);

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(new List<string> { seriestitle, part }, ImportMode.Move, _series, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
            Mocker.GetMock<IDownloadedChaptersImportService>().Verify(s => s.ProcessPath(Path.Combine(_unsorted, "Mixed"), It.IsAny<ImportMode>(), It.IsAny<Series>(), null), Times.Never());
        }

        [TestCase(IdentificationDecision.NeedsReview)]
        [TestCase(IdentificationDecision.Unknown)]
        public void should_leave_files_without_automatic_match(IdentificationDecision decision)
        {
            GivenGroup(decision, GivenFile("Series Title 001.cbz"));

            Subject.ScanAll();

            Mocker.GetMock<IDownloadedChaptersImportService>().Verify(s => s.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), null), Times.Never());
            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Never());
            Mocker.GetMock<IDiskProvider>().Verify(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<IDiskProvider>().Verify(s => s.DeleteFile(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_leave_file_far_from_its_work()
        {
            var file = GivenFile("Series Title 001.cbz");
            var group = GivenGroup(IdentificationDecision.Automatic, file);
            group.Files[0].PageCount = 96;
            group.Candidate.MappedWorks = new Dictionary<string, List<Work>> { { file, new List<Work> { new Work { PageCount = 180 } } } };
            group.WorkDistances = SeriesMatchReasons.WorkDistances(group);

            Subject.ScanAll();

            Mocker.GetMock<IDownloadedChaptersImportService>().Verify(s => s.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), null), Times.Never());
            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Never());
        }

        [Test]
        public void should_leave_file_whose_cover_year_conflicts()
        {
            var first = GivenFile("Series Title 001 (1940).cbz");
            var other = GivenFile("Series Title 002 (2016) (Digital).cbz");
            var group = GivenGroup(IdentificationDecision.Automatic, first, other);
            group.Files[0].Year = 1940;
            group.Files[1].Year = 2016;
            group.Candidate.MappedWorks = new Dictionary<string, List<Work>>
            {
                { first, new List<Work> { new Work { Number = 1, ReleaseDate = "1940-04" } } },
                { other, new List<Work> { new Work { Number = 2, ReleaseDate = "1940-07" } } }
            };
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<LocalSeriesGroup>(), It.IsAny<IdentificationConfig>()))
                  .Callback<LocalSeriesGroup, IdentificationConfig>((g, _) =>
                  {
                      g.Candidate = g.Files.All(f => f.Year == 1940) ? group.Candidate : null;
                      g.Decision = g.Candidate == null ? IdentificationDecision.Unknown : IdentificationDecision.Automatic;
                  });

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(It.Is<List<string>>(l => l.SequenceEqual(new[] { first })), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_skip_recently_written_files()
        {
            var recent = GivenFile("Series Title 001.cbz");
            var old = GivenFile("Series Title 002.cbz");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(recent)).Returns(DateTime.UtcNow.AddMinutes(-1));

            Subject.ScanAll();

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.Is<List<string>>(l => l.SequenceEqual(new[] { old })), It.IsAny<IdentificationConfig>()), Times.Once());
        }

        [Test]
        public void should_skip_ignored_files_inside_unsorted()
        {
            var file = GivenFile("Series Title 001.cbz");
            GivenFile(@".ignore\Series Title 002.cbz");

            Subject.ScanAll();

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.Is<List<string>>(l => l.SequenceEqual(new[] { file })), It.IsAny<IdentificationConfig>()), Times.Once());
        }

        [Test]
        public void should_match_unsorted_folder_case_insensitively()
        {
            var unsorted = @"C:\Comics\.Unsorted".AsOsAgnostic();
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new[] { unsorted });

            Subject.ScanAll();

            Mocker.GetMock<IDiskScanService>().Verify(s => s.GetMediaFiles(unsorted, true), Times.Once());
        }

        [Test]
        public void should_not_create_or_delete_unsorted_folder()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new string[0]);

            Subject.ScanAll();

            Mocker.GetMock<IDiskProvider>().Verify(s => s.CreateFolder(It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IDiskProvider>().Verify(s => s.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()), Times.Never());
        }

        [Test]
        public void should_never_process_unsorted_folder_itself()
        {
            var file = GivenFile("Series Title 001.cbz");
            GivenGroup(IdentificationDecision.Automatic, file);

            Subject.ScanAll();

            Mocker.GetMock<IDownloadedChaptersImportService>().Verify(s => s.ProcessPath(_unsorted, It.IsAny<ImportMode>(), It.IsAny<Series>(), null), Times.Never());
        }

        [Test]
        public void should_scan_single_root_folder()
        {
            Subject.ScanRootFolder(_root);

            Mocker.GetMock<IDiskScanService>().Verify(s => s.GetMediaFiles(_unsorted, true), Times.Once());
        }

        [Test]
        public void should_not_depend_on_metadata_source()
        {
            var parameters = typeof(UnsortedFolderScanner).GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType).ToList();

            parameters.Should().NotContain(new[] { typeof(ISearchForNewSeries), typeof(IProvideSeriesInfo), typeof(IExternalLinkResolver) });
        }
    }
}
