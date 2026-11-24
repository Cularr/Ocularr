using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download.CompletedDownloadServiceTests
{
    [TestFixture]
    public class MultiVolumeImportFixture : CoreTest<CompletedDownloadService>
    {
        private TrackedDownload _trackedDownload;
        private List<Work> _volumes;

        [SetUp]
        public void Setup()
        {
            _volumes = Enumerable.Range(1, 2).Select(n => new Work { Id = n, Kind = WorkKind.Volume, Number = n }).ToList();

            var completed = Builder<DownloadClientItem>.CreateNew()
                                                       .With(h => h.Status = DownloadItemStatus.Completed)
                                                       .With(h => h.OutputPath = new OsPath(@"C:\DropFolder\MyDownload".AsOsAgnostic()))
                                                       .With(h => h.Title = "Series Title v01-02 (Digital)")
                                                       .Build();

            _trackedDownload = Builder<TrackedDownload>.CreateNew()
                                                       .With(c => c.State = TrackedDownloadState.Downloading)
                                                       .With(c => c.DownloadItem = completed)
                                                       .With(c => c.RemoteWork = new RemoteWork
                                                       {
                                                           Series = new Series(),
                                                           ParsedWorkInfo = Parser.Parser.ParseTitle(completed.Title),
                                                           Works = _volumes
                                                       })
                                                       .Build();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks { Works = _volumes });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(new WorkCoverage());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work>());

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<WorkHistory>());

            Mocker.GetMock<IProvideImportItemService>()
                  .Setup(s => s.ProvideImportItem(It.IsAny<DownloadClientItem>(), It.IsAny<DownloadClientItem>()))
                  .Returns<DownloadClientItem, DownloadClientItem>((i, p) => i);
        }

        private void GivenImportedVolumes(IEnumerable<Work> volumes)
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(volumes.Select(v => new ImportResult(
                          new ImportDecision(
                              new LocalWork { Path = $@"C:\TestPath\Series Title v{v.Number:00} (Digital).cbz", Works = new List<Work> { v } })))
                      .ToList());
        }

        [Test]
        public void should_not_mark_multi_volume_download_as_imported_if_only_first_volume_was_imported()
        {
            GivenImportedVolumes(_volumes.Take(1));

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Never());

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);
            ExceptionVerification.ExpectedWarns(1);
        }

        private List<ImportResult> GivenOtherSeriesImports(int imported)
        {
            var other = Enumerable.Range(1, 2).Select(n => new Work { Id = 10 + n, Kind = WorkKind.Volume, Number = n }).ToList();
            var series = new Series { Id = 5 };
            var results = other.Select(v => new ImportResult(new ImportDecision(new LocalWork { Path = $@"C:\TestPath\Other v{v.Number:00}.cbz".AsOsAgnostic(), Series = series, Works = new List<Work> { v } })))
                               .Select((r, i) => i < imported ? r : new ImportResult(r.ImportDecision, "Failed to move"))
                               .ToList();

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(results);
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(5))
                  .Returns(new SeriesWorks { Works = other });
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), series))
                  .Returns(other);

            return results;
        }

        [Test]
        public void should_keep_release_details_when_following_series_named_by_tags()
        {
            var release = new ReleaseInfo { IndexerId = 1 };
            _trackedDownload.RemoteWork.Release = release;
            _trackedDownload.RemoteWork.Languages = new List<Language> { Language.English };
            var results = GivenOtherSeriesImports(1);

            Subject.VerifyImport(_trackedDownload, results);

            _trackedDownload.RemoteWork.Series.Id.Should().Be(5);
            _trackedDownload.RemoteWork.Release.Should().BeSameAs(release);
            _trackedDownload.RemoteWork.Languages.Should().Equal(Language.English);
            _trackedDownload.RemoteWork.SeriesWorks.Works.Should().OnlyContain(w => w.Id > 10);
        }

        [Test]
        public void should_complete_download_imported_into_series_named_by_tags()
        {
            GivenOtherSeriesImports(2);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
            _trackedDownload.RemoteWork.Series.Id.Should().Be(5);
        }

        [Test]
        public void should_not_complete_partial_import_into_series_named_by_tags()
        {
            GivenOtherSeriesImports(1);

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Never());
            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_follow_series_named_by_tags_when_verifying_external_scan()
        {
            var results = GivenOtherSeriesImports(2);

            Subject.VerifyImport(_trackedDownload, results).Should().BeTrue();
            _trackedDownload.RemoteWork.Series.Id.Should().Be(5);
        }

        [Test]
        public void should_fail_download_when_several_files_are_password_protected()
        {
            _trackedDownload.RemoteWork.Release = new ReleaseInfo { IndexerId = 1 };
            Mocker.SetConstant<IRejectedImportService>(Mocker.Resolve<RejectedImportService>());
            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(_volumes.Select(v => new ImportResult(
                          new ImportDecision(
                              new LocalWork { Path = $@"C:\TestPath\Series Title v{v.Number:00} (Digital).cbz", Works = new List<Work> { v } },
                              new ImportRejection(ImportRejectionReason.PasswordProtected, "File is password protected")),
                          "File is password protected"))
                      .ToList());

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.FailedPending);
        }

        [Test]
        public void should_mark_multi_volume_download_as_imported_if_all_volumes_were_imported()
        {
            GivenImportedVolumes(_volumes);

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Once());

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }
    }
}
