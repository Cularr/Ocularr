using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UnsortedLeftoversFixture : CoreTest<UnsortedFolderScanner>
    {
        private readonly string _root = @"C:\Comics".AsOsAgnostic();
        private readonly string _unsorted = @"C:\Comics\.unsorted".AsOsAgnostic();
        private List<LocalSeriesGroup> _groups;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IEvidenceConsumerService>()
                  .Setup(s => s.Read(It.IsAny<List<LocalWorkEvidence>>(), It.IsAny<EvidencePurpose>()))
                  .Returns<List<LocalWorkEvidence>, EvidencePurpose>((f, _) => f);
            Mocker.GetMock<IEvidenceReader>()
                  .Setup(s => s.Read(It.IsAny<IEnumerable<string>>()))
                  .Returns<IEnumerable<string>>(p => p.Select(f => new LocalWorkEvidence { Path = f }).ToList());
            _groups = new List<LocalSeriesGroup>();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_root)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new[] { _unsorted });
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_unsorted, true)).Returns(() => _groups.SelectMany(g => g.Files).Select(f => f.Path).ToArray());
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(() => _groups);
            Mocker.GetMock<IFolderPresampleService>()
                  .Setup(s => s.SplitGroup(It.IsAny<string>(), It.IsAny<LocalSeriesGroup>(), It.IsAny<Language>()))
                  .Returns<string, LocalSeriesGroup, Language>((_, g, _) => new List<LocalSeriesGroup> { g });

            Mocker.SetConstant<IUnsortedFileResolver>(Mocker.Resolve<UnsortedFileResolver>());
        }

        private LocalSeriesGroup GivenGroup(string key, IdentificationDecision decision, params LocalWorkEvidence[] files)
        {
            var group = new LocalSeriesGroup(key, files.ToList()) { Decision = decision, Reasons = new List<string> { "no second agreeing fact" } };
            _groups.Add(group);

            return group;
        }

        private LocalWorkEvidence File(string relative, string tagSeries = null)
        {
            var name = Path.GetFileName(relative);

            return new LocalWorkEvidence { Path = Path.Combine(_unsorted, relative.AsOsAgnostic()), SeriesTitle = tagSeries, FileInfo = Parser.Parser.ParsePath(name) };
        }

        [Test]
        public void should_list_one_row_per_group()
        {
            GivenGroup("title:seriestitle", IdentificationDecision.NeedsReview, File(@"Series Title\Series Title 001.cbz", "Series Title"), File(@"Series Title\Series Title 002.cbz"));
            GivenGroup("title:otherseries", IdentificationDecision.Unknown, File("Other Series 001.cbz"));

            var items = Subject.GetLeftovers(_root);

            items.Should().HaveCount(2);

            var seriestitle = items.Single(i => i.GroupKey == "title:seriestitle");
            seriestitle.Name.Should().Be("Series Title");
            seriestitle.Path.Should().Be(_unsorted);
            seriestitle.RelativePath.Should().Be(Path.Combine(".unsorted", "Series Title"));
            seriestitle.FileCount.Should().Be(2);
            seriestitle.Files.Should().Equal(Path.Combine(".unsorted", "Series Title", "Series Title 001.cbz"), Path.Combine(".unsorted", "Series Title", "Series Title 002.cbz"));
            seriestitle.Reason.Should().Be("no second agreeing fact");

            items.Single(i => i.GroupKey == "title:otherseries").Name.Should().Be("Other Series");
        }

        [Test]
        public void should_prefer_tag_title_over_file_title()
        {
            GivenGroup("id:metron:1", IdentificationDecision.NeedsReview, File("Series Title Vol 1.cbz"), File("Series Title Vol 2.cbz", "Series Title (2012)"));

            Subject.GetLeftovers(_root).Single().Name.Should().Be("Series Title (2012)");
        }

        [Test]
        public void should_not_ask_gutter_when_listing()
        {
            GivenGroup("title:seriestitle", IdentificationDecision.Unknown, File("Series Title 001.cbz"));

            Subject.GetLeftovers(_root);

            Mocker.GetMock<IRemoteSeriesCandidateService>().Verify(s => s.Identify(It.IsAny<LocalSeriesGroup>(), It.IsAny<Language>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IDownloadedChaptersImportService>().Verify(s => s.ProcessPath(It.IsAny<string>(), It.IsAny<NzbDrone.Core.MediaFiles.ChapterImport.ImportMode>(), It.IsAny<Series>(), null), Times.Never());
            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), It.IsAny<NzbDrone.Core.MediaFiles.ChapterImport.ImportMode>(), It.IsAny<Series>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Never());
        }

        [Test]
        public void should_list_nothing_without_unsorted_folder()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new string[0]);

            Subject.GetLeftovers(_root).Should().BeEmpty();
        }

        [Test]
        public void should_import_listed_files_inside_unsorted_only()
        {
            var series = new Series { Id = 1, Title = "Series Title" };

            Subject.ImportFiles(series, _root, new List<string> { Path.Combine(".unsorted", "Series Title 001.cbz"), Path.Combine("Series Title", "Series Title 002.cbz") });

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(new List<string> { Path.Combine(_unsorted, "Series Title 001.cbz") }, NzbDrone.Core.MediaFiles.ChapterImport.ImportMode.Move, series, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_let_consumers_add_evidence_to_listed_files()
        {
            var series = new Series { Id = 1, Title = "Series Title" };
            var path = Path.Combine(_unsorted, "Series Title 001.cbz");
            var evidence = new LocalWorkEvidence { Path = path, Volume = 12 };
            Mocker.GetMock<IEvidenceConsumerService>()
                  .Setup(s => s.Read(It.IsAny<List<LocalWorkEvidence>>(), EvidencePurpose.ExistingFile))
                  .Returns(new List<LocalWorkEvidence> { evidence });

            Subject.ImportFiles(series, _root, new List<string> { Path.Combine(".unsorted", "Series Title 001.cbz") });

            Mocker.GetMock<IUnsortedFilesImportService>()
                  .Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), NzbDrone.Core.MediaFiles.ChapterImport.ImportMode.Move, series, It.Is<IReadOnlyDictionary<string, LocalWorkEvidence>>(e => e[path] == evidence)), Times.Once());
        }
    }
}
