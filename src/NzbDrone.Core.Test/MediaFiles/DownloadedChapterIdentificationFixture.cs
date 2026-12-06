using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class DownloadedChapterIdentificationFixture : CoreTest<DownloadedChaptersImportService>
    {
        private readonly string _folder = @"C:\Downloads\Some Release".AsOsAgnostic();
        private readonly string _file = @"C:\Downloads\Some Release\Series Title 001.cbz".AsOsAgnostic();
        private Series _primarySeries;
        private Series _other;
        private List<ImportDecision> _imported;
        private IReadOnlyDictionary<string, LocalWorkEvidence> _evidence;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenDownloadImport();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch(It.IsAny<string>()))
                  .Returns(new FindSeriesResult(null, SeriesMatchType.Unknown));

            _primarySeries = new Series { Id = 1, Title = "Series Title", Path = @"C:\Comics\Series Title".AsOsAgnostic() };
            _other = new Series { Id = 2, Title = "Other", Path = @"C:\Comics\Other".AsOsAgnostic() };
            _imported = null;
            _evidence = null;

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_folder)).Returns(true);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_folder, It.IsAny<bool>())).Returns(new[] { _file });
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns<List<string>, Series, DownloadClientItem, ParsedWorkInfo, ParsedWorkInfo, bool, bool, IReadOnlyDictionary<string, LocalWorkEvidence>>((files, series, _, _, _, _, _, evidence) =>
                  {
                      _evidence = evidence;
                      return files.Select(f => new ImportDecision(new LocalWork { Path = f, Series = series })).ToList();
                  });

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Callback<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => _imported = d)
                  .Returns(new List<ImportResult>());
        }

        private void GivenGrabbed(string downloadId)
        {
            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find(downloadId, WorkHistoryEventType.Grabbed))
                  .Returns(new List<WorkHistory> { new WorkHistory { EventType = WorkHistoryEventType.Grabbed } });
        }

        private LocalSeriesGroup GivenIdentification(Series series, IdentificationDecision decision, ExternalLink link = null)
        {
            var file = new LocalWorkEvidence { Path = _file };

            if (link != null)
            {
                file.Links.Add(link);
            }

            var group = new LocalSeriesGroup("key", new List<LocalWorkEvidence> { file })
            {
                Candidate = series == null ? null : new CandidateSeries(series),
                Distance = new Distance(),
                Decision = decision
            };

            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup> { group });

            return group;
        }

        [Test]
        public void should_never_override_grabbed_series()
        {
            GivenGrabbed("grab");

            Subject.ProcessPath(_folder, ImportMode.Auto, _primarySeries, new DownloadClientItem { DownloadId = "grab", Title = "Other 001" });

            _imported.Should().OnlyContain(d => d.LocalWork.Series == _primarySeries && d.Approved);
            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()), Times.Never());
        }

        [Test]
        public void should_prefer_tag_link_over_release_name()
        {
            var link = new ExternalLink { Name = "Metron", ExternalId = "1" };
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic, link);

            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.FindSeriesByLink(link)).Returns(_primarySeries);
            Mocker.GetMock<IParsingService>().Setup(s => s.GetSeriesMatch("Some Release")).Returns(new FindSeriesResult(_other, SeriesMatchType.Title));

            Subject.ProcessPath(_folder);

            _imported.Should().OnlyContain(d => d.LocalWork.Series == _primarySeries);
        }

        [Test]
        public void should_use_tags_before_folder_name()
        {
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);

            Mocker.GetMock<IParsingService>().Setup(s => s.GetSeriesMatch("Some Release")).Returns(new FindSeriesResult(_other, SeriesMatchType.Title));

            Subject.ProcessPath(_folder);

            _imported.Should().OnlyContain(d => d.LocalWork.Series == _primarySeries && d.Approved);
        }

        [Test]
        public void should_identify_download_without_grab_by_tags()
        {
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);

            Mocker.GetMock<IParsingService>().Setup(s => s.GetSeriesMatch(It.IsAny<string>())).Returns(new FindSeriesResult(_other, SeriesMatchType.Title));

            Subject.ProcessPath(_folder, ImportMode.Auto, _other, new DownloadClientItem { DownloadId = "nograb", Title = "Other 001" });

            _imported.Should().OnlyContain(d => d.LocalWork.Series == _primarySeries && d.Approved);
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Verify(s => s.Identify(It.IsAny<List<string>>(), It.Is<IdentificationConfig>(c => c.Names.SequenceEqual(new[] { "Some Release", "Other 001" }))), Times.Once());
        }

        [Test]
        public void should_resolve_series_from_tags_when_name_fails()
        {
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);

            Subject.ProcessPath(_folder);

            _imported.Should().OnlyContain(d => d.LocalWork.Series == _primarySeries && d.Approved);
        }

        [Test]
        public void should_accept_release_name_series_and_reject_contradicting_tags()
        {
            var second = Path.Combine(_folder, "Series Title 002.cbz");
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_folder, It.IsAny<bool>())).Returns(new[] { _file, second });
            var groups = new List<LocalSeriesGroup>
            {
                new LocalSeriesGroup("a", new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = _file } }) { Decision = IdentificationDecision.NeedsReview },
                new LocalSeriesGroup("b", new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = second } }) { Decision = IdentificationDecision.NeedsReview }
            };

            Mocker.GetMock<ISeriesIdentificationService>().Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>())).Returns(groups);
            Mocker.GetMock<IParsingService>().Setup(s => s.GetSeriesMatch("Some Release")).Returns(new FindSeriesResult(_other, SeriesMatchType.Title));
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.MatchNamedSeries(groups, _other))
                  .Returns(new LocalSeriesGroup("name", groups.SelectMany(g => g.Files).ToList())
                  {
                      Candidate = new CandidateSeries(_other),
                      Decision = IdentificationDecision.Automatic,
                      TagConflicts = new Dictionary<string, string> { { second, "Tags say series Series Title, release is Other" } }
                  });

            Subject.ProcessPath(_folder);

            _imported.Should().HaveCount(2).And.OnlyContain(d => d.LocalWork.Series == _other);
            _imported.Single(d => d.LocalWork.Path == _file).Approved.Should().BeTrue();
            _imported.Single(d => d.LocalWork.Path == second).Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.SeriesTagMismatch);
        }

        [Test]
        public void should_reject_pack_members_tagged_for_another_series()
        {
            var staged = @"C:\Temp\ocularr_unpack\pack\Other Series 001.cbz".AsOsAgnostic();
            var extraction = new ArchivePackExtraction { PackPath = _file, StagingFolder = Path.GetDirectoryName(staged) };
            extraction.Files.Add(staged);
            var members = new List<LocalSeriesGroup> { new LocalSeriesGroup("pack", new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = staged } }) };

            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.IsPack(_file)).Returns(true);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.Extract(_file)).Returns(extraction);
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.Is<List<string>>(l => l.Contains(staged)), It.Is<IdentificationConfig>(c => c.ForImport)))
                  .Returns(members);
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.MatchNamedSeries(members, _primarySeries))
                  .Returns(new LocalSeriesGroup("name", members[0].Files)
                  {
                      Candidate = new CandidateSeries(_primarySeries),
                      Decision = IdentificationDecision.Automatic,
                      TagConflicts = new Dictionary<string, string> { { staged, "Tags say series Other Series, release is Series Title" } }
                  });

            Subject.ProcessPath(_folder);

            _imported.Should().ContainSingle().Which.Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.SeriesTagMismatch);
        }

        [Test]
        public void should_hand_identification_evidence_of_linked_download_to_decisions()
        {
            var link = new ExternalLink { Name = "Metron", ExternalId = "1" };
            var group = GivenIdentification(_primarySeries, IdentificationDecision.Automatic, link);
            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.FindSeriesByLink(link)).Returns(_primarySeries);

            Subject.ProcessPath(_folder);

            _evidence.Should().ContainKey(_file).WhoseValue.Should().BeSameAs(group.Files[0]);
        }

        [Test]
        public void should_hand_pack_member_evidence_to_decisions()
        {
            var staged = @"C:\Temp\ocularr_unpack\pack\Series Title 001.cbz".AsOsAgnostic();
            var extraction = new ArchivePackExtraction { PackPath = _file, StagingFolder = Path.GetDirectoryName(staged) };
            extraction.Files.Add(staged);
            var members = new List<LocalSeriesGroup> { new LocalSeriesGroup("pack", new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = staged } }) };

            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.IsPack(_file)).Returns(true);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.Extract(_file)).Returns(extraction);
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.Is<List<string>>(l => l.Contains(staged)), It.Is<IdentificationConfig>(c => c.ForImport)))
                  .Returns(members);

            Subject.ProcessPath(_folder);

            _evidence.Should().ContainKey(staged).WhoseValue.Should().BeSameAs(members[0].Files[0]);
        }

        [Test]
        public void should_keep_unknown_series_when_tags_are_not_automatic()
        {
            GivenIdentification(_primarySeries, IdentificationDecision.NeedsReview);

            var results = Subject.ProcessPath(_folder);

            results.Should().ContainSingle().Which.ImportDecision.Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.UnknownSeries);
            _imported.Should().BeNull();
        }

        [Test]
        public void should_identify_single_file_by_tags()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_file)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_file)).Returns(true);
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);

            Subject.ProcessPath(_file);

            _imported.Should().OnlyContain(d => d.LocalWork.Series == _primarySeries);
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Verify(s => s.Identify(It.Is<List<string>>(l => l.Single() == _file), It.Is<IdentificationConfig>(c => c.Names.Contains(Path.GetFileNameWithoutExtension(_file)))), Times.Once());
        }

        [Test]
        public void should_not_import_download_inside_ignore()
        {
            var ignored = @"C:\Downloads\.ignore\Series Title 001.cbz".AsOsAgnostic();
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(ignored)).Returns(true);
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);

            Subject.ProcessPath(ignored, ImportMode.Auto, _primarySeries, new DownloadClientItem { DownloadId = "grab", Title = "Series Title 001" });

            _imported.Should().BeNull();
        }

        [Test]
        public void should_identify_downloads_for_import()
        {
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);

            Subject.ProcessPath(_folder);

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.Is<IdentificationConfig>(c => c.ForImport)), Times.Once());
        }

        [Test]
        public void should_identify_downloads_as_new_downloads()
        {
            GivenIdentification(_primarySeries, IdentificationDecision.Automatic);

            Subject.ProcessPath(_folder);

            Mocker.GetMock<ISeriesIdentificationService>().Verify(s => s.Identify(It.IsAny<List<string>>(), It.Is<IdentificationConfig>(c => c.Purpose == EvidencePurpose.NewDownload)), Times.Once());
        }

        [Test]
        public void should_not_depend_on_metadata_source()
        {
            var parameters = typeof(DownloadedChaptersImportService).GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType).ToList();

            parameters.Should().NotContain(new[] { typeof(ISearchForNewSeries), typeof(IProvideSeriesInfo), typeof(IExternalLinkResolver) });
        }

        [Test]
        public void should_not_clean_up_unsorted_folder_holding_rejected_files()
        {
            var folder = Path.Combine(@"C:\Comics\.unsorted".AsOsAgnostic(), "Series Title v01");

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(folder)).Returns(true);
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(folder, It.IsAny<bool>())).Returns(new[] { Path.Combine(folder, "Series Title 001.cbz") });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(folder, true)).Returns(new[] { Path.Combine(folder, "Series Title 001 extra.cbz") });
            Mocker.GetMock<IDetectSample>().Setup(s => s.IsSample(It.IsAny<Series>(), It.IsAny<string>(), It.IsAny<bool>())).Returns(DetectSampleResult.Sample);
            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => d.Select(i => new ImportResult(i)).ToList());

            Mocker.GetMock<IUnsortedUpgradeSpecification>().Setup(s => s.IsSatisfiedBy(It.IsAny<LocalWork>())).Returns(ImportSpecDecision.Accept());

            Subject.ProcessPath(folder, ImportMode.Move, _primarySeries);

            Mocker.GetMock<IDiskProvider>().Verify(s => s.DeleteFolder(folder, It.IsAny<bool>()), Times.Never());
        }
    }
}
