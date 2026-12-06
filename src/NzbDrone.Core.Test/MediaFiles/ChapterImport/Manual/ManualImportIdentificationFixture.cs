using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Manual
{
    [TestFixture]
    public class ManualImportIdentificationFixture : CoreTest<ManualImportService>
    {
        private readonly string _folder = @"C:\Test\Downloads\Unknown Folder".AsOsAgnostic();
        private readonly string _file = @"C:\Test\Downloads\Unknown Folder\Series Title 001.cbz".AsOsAgnostic();
        private Series _series;
        private LocalWorkEvidence _file1;
        private IReadOnlyDictionary<string, LocalWorkEvidence> _evidence;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IImportSeriesMatchService>(Mocker.Resolve<ImportSeriesMatchService>());
            Mocker.SetConstant<IManualImportSeriesResolver>(Mocker.Resolve<ManualImportSeriesResolver>());

            _series = new Series { Id = 1, Title = "Series Title", Path = @"C:\Test\Comic\Series Title".AsOsAgnostic() };
            _file1 = new LocalWorkEvidence { Path = _file };
            _evidence = null;

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_folder)).Returns(true);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_folder, It.IsAny<bool>())).Returns(new[] { _file });
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_folder)).Returns(new string[0]);

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns<List<string>, Series, DownloadClientItem, ParsedWorkInfo, ParsedWorkInfo, bool, bool, IReadOnlyDictionary<string, LocalWorkEvidence>>((files, series, _, _, _, _, _, evidence) =>
                  {
                      _evidence = evidence;
                      return files.Select(f => new ImportDecision(new LocalWork { Path = f, Series = series })).ToList();
                  });
        }

        private void GivenIdentification(IdentificationDecision decision, params string[] reasons)
        {
            var group = new LocalSeriesGroup("key", new List<LocalWorkEvidence> { _file1 })
            {
                Candidate = decision == IdentificationDecision.Unknown ? null : new CandidateSeries(_series),
                Distance = new Distance(),
                Decision = decision,
                Reasons = reasons.ToList()
            };

            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup> { group });
        }

        [Test]
        public void should_resolve_tagged_files_in_unknown_folder()
        {
            GivenIdentification(IdentificationDecision.Automatic);

            var items = Subject.GetMediaFiles(_folder, null, null, false);

            items.Should().ContainSingle().Which.Series.Should().BeSameAs(_series);
            items[0].Rejections.Should().BeEmpty();
        }

        [Test]
        public void should_pass_folder_name_to_identification()
        {
            GivenIdentification(IdentificationDecision.Automatic);

            Subject.GetMediaFiles(_folder, null, null, false);

            Mocker.GetMock<ISeriesIdentificationService>()
                  .Verify(s => s.Identify(It.Is<List<string>>(l => l.Contains(_file)), It.Is<IdentificationConfig>(c => c.Names.Contains("Unknown Folder"))), Times.Once());
        }

        [Test]
        public void should_identify_listed_files_for_import()
        {
            GivenIdentification(IdentificationDecision.Automatic);

            Subject.GetMediaFiles(_folder, null, null, false);

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.Is<IdentificationConfig>(c => c.ForImport)), Times.Once());
        }

        [Test]
        public void should_identify_listed_files_for_browsing()
        {
            GivenIdentification(IdentificationDecision.Automatic);

            Subject.GetMediaFiles(_folder, null, null, false);

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.Is<IdentificationConfig>(c => c.Purpose == EvidencePurpose.Browse)), Times.Once());
        }

        [Test]
        public void should_return_review_row_with_one_series_and_reason()
        {
            GivenIdentification(IdentificationDecision.NeedsReview, "page count 96 vs 180");

            var item = Subject.GetMediaFiles(_folder, null, null, false).Single();

            item.Series.Should().BeSameAs(_series);
            item.SeriesMatch.Decision.Should().Be(IdentificationDecision.NeedsReview);
            item.Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.SeriesMatchNotClose && r.Message == "page count 96 vs 180");
        }

        [Test]
        public void should_hand_identification_evidence_to_decisions()
        {
            GivenIdentification(IdentificationDecision.Automatic);

            Subject.GetMediaFiles(_folder, null, null, false);

            _evidence.Should().ContainKey(_file).WhoseValue.Should().BeSameAs(_file1);
        }

        [Test]
        public void should_hand_evidence_of_unknown_group_to_decisions_for_tracked_download()
        {
            var item = new DownloadClientItem { Title = "Unknown Folder", OutputPath = new OsPath(_folder) };
            GivenIdentification(IdentificationDecision.Unknown);
            Mocker.GetMock<ITrackedDownloadService>().Setup(s => s.Find("dl")).Returns(new TrackedDownload { DownloadItem = item, ImportItem = item, RemoteWork = new RemoteWork { Series = _series } });

            Subject.GetMediaFiles(null, "dl", null, false).Should().ContainSingle().Which.Series.Should().BeSameAs(_series);

            _evidence.Should().ContainKey(_file).WhoseValue.Should().BeSameAs(_file1);
        }

        [Test]
        public void should_return_unknown_series_when_not_in_library()
        {
            GivenIdentification(IdentificationDecision.Unknown, "no matching series");

            var item = Subject.GetMediaFiles(_folder, null, null, false).Single();

            item.Series.Should().BeNull();
            item.Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.UnknownSeries);
        }

        [Test]
        public void should_resolve_folder_name_when_folder_has_over_100_files()
        {
            var files = Enumerable.Range(1, 101).Select(i => System.IO.Path.Combine(_folder, $"Series Title {i:000}.cbz")).ToArray();
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_folder, It.IsAny<bool>())).Returns(files);
            Mocker.GetMock<IParsingService>().Setup(s => s.GetSeries("Unknown Folder")).Returns(_series);

            Subject.GetMediaFiles(_folder, null, null, false).Should().HaveCount(101).And.OnlyContain(i => i.Series == _series);
        }

        [Test]
        public void should_not_identify_when_series_is_given()
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(_series);

            Subject.GetMediaFiles(_folder, null, 1, false).Single().Series.Should().BeSameAs(_series);

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()), Times.Never());
        }

        [TestCase(@"C:\Test\Library\.ignore")]
        [TestCase(@"C:\Test\Library\.Ignore\Series Title")]
        public void should_return_nothing_for_ignored_folder(string path)
        {
            path = path.AsOsAgnostic();
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(path)).Returns(true);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(path, It.IsAny<bool>())).Returns(new[] { System.IO.Path.Combine(path, "Series Title 001.cbz") });

            Subject.GetMediaFiles(path, null, null, false).Should().BeEmpty();
        }

        [Test]
        public void should_not_depend_on_metadata_source()
        {
            var parameters = typeof(ManualImportService).GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType).ToList();

            parameters.Should().NotContain(new[] { typeof(ISearchForNewSeries), typeof(IProvideSeriesInfo), typeof(IExternalLinkResolver) });
        }
    }
}
