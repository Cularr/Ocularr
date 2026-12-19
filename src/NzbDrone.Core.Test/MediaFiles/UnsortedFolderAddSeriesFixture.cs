using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UnsortedFolderAddSeriesFixture : CoreTest<UnsortedFolderScanner>
    {
        private readonly string _root = @"C:\Comics".AsOsAgnostic();
        private readonly string _unsorted = @"C:\Comics\.unsorted".AsOsAgnostic();
        private string _file;
        private RootFolder _rootFolder;
        private Series _remote;
        private LocalSeriesGroup _group;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IImportSeriesMatchService>(Mocker.Resolve<ImportSeriesMatchService>());
            _file = Path.Combine(_unsorted, "Series Title 001.cbz");
            _rootFolder = new RootFolder
            {
                Path = _root,
                DefaultQualityProfileId = 2,
                DefaultEditionProfileId = 3,
                DefaultMonitorOption = MonitorTypes.Future,
                DefaultNewItemMonitorOption = NewItemMonitorTypes.None,
                DefaultTags = new HashSet<int> { 7 }
            };
            _remote = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title" };
            _group = new LocalSeriesGroup("key", new List<LocalWorkEvidence> { new LocalWorkEvidence { Path = _file } }) { Decision = IdentificationDecision.Unknown };

            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns(new List<RootFolder> { _rootFolder });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_root)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new[] { _unsorted });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(It.IsAny<string>())).Returns(DateTime.UtcNow.AddHours(-1));
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_unsorted, true)).Returns(new[] { _file });
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(() => new List<LocalSeriesGroup> { _group });
            Mocker.GetMock<IQualityProfileService>().Setup(s => s.Exists(2)).Returns(true);
            Mocker.GetMock<IEditionProfileService>().Setup(s => s.GetOrDefault(3)).Returns(new EditionProfile { Id = 3 });
            Mocker.GetMock<IConfigService>().SetupGet(s => s.PreferredMetadataLanguage).Returns(Language.English.Id);
        }

        private void GivenRemoteMatch(IdentificationDecision decision, Series series = null)
        {
            Mocker.GetMock<IRemoteSeriesCandidateService>()
                  .Setup(s => s.Identify(_group, It.IsAny<Language>(), It.IsAny<string>()))
                  .Callback<LocalSeriesGroup, Language, string>((g, _, _) =>
                  {
                      g.Candidate = new CandidateSeries(series ?? _remote);
                      g.Distance = new Distance();
                      g.Decision = decision;
                  });
        }

        [Test]
        public void should_add_corroborated_gutter_match_with_root_folder_defaults()
        {
            GivenRemoteMatch(IdentificationDecision.Automatic);

            Subject.ScanAll();

            Mocker.GetMock<IAddSeriesService>()
                  .Verify(s => s.AddSeries(It.Is<Series>(n => n.ForeignSeriesId == _remote.ForeignSeriesId &&
                                                              n.RootFolderPath == _root &&
                                                              n.QualityProfileId == 2 &&
                                                              n.EditionProfileId == 3 &&
                                                              n.MonitorNewItems == NewItemMonitorTypes.None &&
                                                              n.Tags.SequenceEqual(new[] { 7 }) &&
                                                              n.AddOptions.Monitor == MonitorTypes.Future &&
                                                              !n.AddOptions.SearchForMissingChapters &&
                                                              !n.AddOptions.SearchForCutoffUnmetChapters)),
                          Times.Once());
            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Never());
        }

        [Test]
        public void should_import_group_files_before_applying_monitoring()
        {
            GivenRemoteMatch(IdentificationDecision.Automatic);

            Subject.ScanAll();

            Mocker.GetMock<IAddSeriesService>()
                  .Verify(s => s.AddSeries(It.Is<Series>(n => n.AddOptions.UnsortedFiles.SequenceEqual(new[] { Path.Combine(".unsorted", "Series Title 001.cbz") }))), Times.Once());
        }

        [Test]
        public void should_not_monitor_series_with_none_default()
        {
            _rootFolder.DefaultMonitorOption = MonitorTypes.None;
            GivenRemoteMatch(IdentificationDecision.Automatic);

            Subject.ScanAll();

            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.Is<Series>(n => n.AddOptions.Monitor == MonitorTypes.None)), Times.Once());
        }

        [Test]
        public void should_import_into_library_series_found_through_gutter()
        {
            var library = new Series { Id = 4, ForeignSeriesId = _remote.ForeignSeriesId, Title = "Series Title" };
            GivenRemoteMatch(IdentificationDecision.Automatic);
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindByForeignSeriesId(_remote.ForeignSeriesId)).Returns(library);

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(new List<string> { _file }, ImportMode.Move, library, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_not_add_bare_title_hit()
        {
            GivenRemoteMatch(IdentificationDecision.NeedsReview);

            Subject.ScanAll();

            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.IsAny<Series>()), Times.Never());
        }

        [TestCase(0)]
        [TestCase(9)]
        public void should_not_add_without_default_quality_profile(int qualityProfileId)
        {
            _rootFolder.DefaultQualityProfileId = qualityProfileId;
            GivenRemoteMatch(IdentificationDecision.Automatic);

            Subject.ScanAll();

            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_not_add_novel()
        {
            GivenRemoteMatch(IdentificationDecision.Automatic, new Series { ForeignSeriesId = Guid.NewGuid(), Title = "Series Title", SeriesType = SeriesType.Novel });

            Subject.ScanAll();

            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_not_ask_gutter_for_automatic_library_match()
        {
            _group.Decision = IdentificationDecision.Automatic;
            _group.Candidate = new CandidateSeries(new Series { Id = 4, Title = "Series Title" });
            _group.Distance = new Distance();

            Subject.ScanAll();

            Mocker.GetMock<IRemoteSeriesCandidateService>().Verify(s => s.Identify(It.IsAny<LocalSeriesGroup>(), It.IsAny<Language>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_ask_gutter_in_new_series_pass()
        {
            Subject.ScanRootFolder(_root);

            Mocker.GetMock<IRemoteSeriesCandidateService>().Verify(s => s.Identify(It.IsAny<LocalSeriesGroup>(), It.IsAny<Language>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_leave_files_when_adding_fails()
        {
            GivenRemoteMatch(IdentificationDecision.Automatic);
            Mocker.GetMock<IAddSeriesService>().Setup(s => s.AddSeries(It.IsAny<Series>())).Throws(new FluentValidation.ValidationException("Path exists"));

            Subject.ScanAll();

            Mocker.GetMock<IUnsortedFilesImportService>().Verify(s => s.ProcessFiles(It.IsAny<List<string>>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
