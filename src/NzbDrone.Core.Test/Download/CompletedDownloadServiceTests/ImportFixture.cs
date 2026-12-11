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
    public class ImportFixture : CoreTest<CompletedDownloadService>
    {
        private TrackedDownload _trackedDownload;
        private Work _chapter1;
        private Work _chapter2;
        private Work _chapter3;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(new WorkCoverage());

            _chapter1 = new Work { Id = 1, VolumeNumber = 1, Number = 1 };
            _chapter2 = new Work { Id = 2, VolumeNumber = 1, Number = 2 };
            _chapter3 = new Work { Id = 2, VolumeNumber = 1, Number = 3 };

            var completed = Builder<DownloadClientItem>.CreateNew()
                                                    .With(h => h.Status = DownloadItemStatus.Completed)
                                                    .With(h => h.OutputPath = new OsPath(@"C:\DropFolder\MyDownload".AsOsAgnostic()))
                                                    .With(h => h.Title = "Drone.S01E01.HDTV")
                                                    .Build();

            var remoteWork = BuildRemoteWork();

            _trackedDownload = Builder<TrackedDownload>.CreateNew()
                    .With(c => c.State = TrackedDownloadState.Downloading)
                    .With(c => c.DownloadItem = completed)
                    .With(c => c.RemoteWork = remoteWork)
                    .Build();

            Mocker.GetMock<IDownloadClient>()
              .SetupGet(c => c.Definition)
              .Returns(new DownloadClientDefinition { Id = 1, Name = "testClient" });

            Mocker.GetMock<IProvideDownloadClient>()
                  .Setup(c => c.Get(It.IsAny<int>()))
                  .Returns(Mocker.GetMock<IDownloadClient>().Object);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.MostRecentForDownloadId(_trackedDownload.DownloadItem.DownloadId))
                  .Returns(new WorkHistory());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch("Drone.S01E01.HDTV"))
                  .Returns(new FindSeriesResult(remoteWork.Series, SeriesMatchType.Title));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<WorkHistory>());

            Mocker.GetMock<IProvideImportItemService>()
                  .Setup(s => s.ProvideImportItem(It.IsAny<DownloadClientItem>(), It.IsAny<DownloadClientItem>()))
                  .Returns<DownloadClientItem, DownloadClientItem>((i, p) => i);

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetWorks(It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                .Returns(new List<Work>());
        }

        private RemoteWork BuildRemoteWork()
        {
            return new RemoteWork
            {
                Series = new Series(),
                Works = new List<Work>
                {
                    _chapter1
                }
            };
        }

        private void GivenABadlyNamedDownload()
        {
            _trackedDownload.DownloadItem.DownloadId = "1234";
            _trackedDownload.DownloadItem.Title = "Droned Pilot"; // Set a badly named download
            Mocker.GetMock<IHistoryService>()
               .Setup(s => s.MostRecentForDownloadId(It.Is<string>(i => i == "1234")))
               .Returns(new WorkHistory() { SourceTitle = "Droned S01E01" });

            Mocker.GetMock<IParsingService>()
               .Setup(s => s.GetSeriesMatch(It.IsAny<string>()))
               .Returns(new FindSeriesResult((Series)null, SeriesMatchType.Title));

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetSeriesMatch("Droned S01E01"))
                .Returns(new FindSeriesResult(BuildRemoteWork().Series, SeriesMatchType.Title));
        }

        private void GivenSeriesMatch()
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch(It.IsAny<string>()))
                  .Returns(new FindSeriesResult(_trackedDownload.RemoteWork.Series, SeriesMatchType.Title));
        }

        [Test]
        public void should_not_mark_as_imported_if_all_files_were_rejected()
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                .Returns(new List<ImportResult>
                {
                    new ImportResult(
                        new ImportDecision(
                            new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Works = { _chapter1 } },
                            new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                        "Test Failure"),

                    new ImportResult(
                        new ImportDecision(
                            new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv", Works = { _chapter2 } },
                            new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                        "Test Failure")
                });

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent<DownloadCompletedEvent>(It.IsAny<DownloadCompletedEvent>()), Times.Never());

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_no_chapters_were_parsed()
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Works = { _chapter1 } }, new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                                   "Test Failure"),

                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv", Works = { _chapter2 } }, new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                                   "Test Failure")
                           });

            _trackedDownload.RemoteWork.Works.Clear();

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_all_files_were_skipped()
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Works = { _chapter1 } }), "Test Failure"),
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv", Works = { _chapter2 } }), "Test Failure")
                           });

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_some_of_chapters_were_not_imported()
        {
            _trackedDownload.RemoteWork.Works = new List<Work>
            {
                new Work(),
                new Work(),
                new Work()
            };

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" })),
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure"),
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure")
                           });

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<WorkHistory>());

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_some_of_chapters_were_not_imported_including_history()
        {
            _trackedDownload.RemoteWork.Works = new List<Work>
                                                      {
                                                          new Work(),
                                                          new Work(),
                                                          new Work()
                                                      };

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" })),
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure"),
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure")
                           });

            var history = Builder<WorkHistory>.CreateListOfSize(2)
                                              .BuildList();

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(history);

            Mocker.GetMock<ITrackedDownloadAlreadyImported>()
                  .Setup(s => s.IsImported(_trackedDownload, history))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_chapters_were_imported()
        {
            var chapter1 = new Work { Id = 1 };
            var chapter2 = new Work { Id = 2 };
            _trackedDownload.RemoteWork.Works = new List<Work> { chapter1, chapter2 };

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Works = new List<Work> { chapter1 } })),

                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv", Works = new List<Work> { chapter2 } }))
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_when_chapter_part_stays_partial()
        {
            var chapter = new Work { Id = 1, Kind = WorkKind.Chapter, FileState = WorkFileState.Partial };
            _trackedDownload.RemoteWork.Works = new List<Work> { chapter };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks { Works = new List<Work> { chapter } });

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Comic c001.1.cbz", Works = new List<Work> { chapter } }))
                           });

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }

        [Test]
        public void should_not_mark_volume_as_imported_if_only_one_chapter_was_imported()
        {
            var volume = new Work { Id = 10, Kind = WorkKind.Volume };
            var chapter1 = new Work { Id = 1 };
            var chapter2 = new Work { Id = 2 };
            _trackedDownload.RemoteWork.Works = new List<Work> { volume };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks
                  {
                      Works = new List<Work> { volume, chapter1, chapter2 },
                      Bindings = new List<WorkBinding>
                      {
                          new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter1.Id },
                          new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter2.Id }
                      }
                  });

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Comic c001.cbz", Works = new List<Work> { chapter1 } }))
                           });

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().NotBe(TrackedDownloadState.Imported);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_mark_as_imported_if_all_chapters_were_imported_including_history()
        {
            var chapter1 = new Work { Id = 1 };
            var chapter2 = new Work { Id = 2 };
            _trackedDownload.RemoteWork.Works = new List<Work> { chapter1, chapter2 };

            Mocker.GetMock<IDownloadedChaptersImportService>()
                .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                .Returns(
                    new List<ImportResult>
                    {
                        new ImportResult(
                            new ImportDecision(
                                new LocalWork
                                {
                                    Path = @"C:\TestPath\Droned.S01E01.mkv", Works = new List<Work> { chapter1 }
                                })),

                        new ImportResult(
                            new ImportDecision(
                                new LocalWork
                                {
                                    Path = @"C:\TestPath\Droned.S01E02.mkv", Works = new List<Work> { chapter2 }
                                }),
                            "Test Failure")
                    });

            var history = Builder<WorkHistory>.CreateListOfSize(2)
                                              .BuildList();

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(history);

            Mocker.GetMock<ITrackedDownloadAlreadyImported>()
                  .Setup(s => s.IsImported(It.IsAny<TrackedDownload>(), It.IsAny<List<WorkHistory>>()))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_double_chapter_file_is_imported()
        {
            var chapter1 = new Work { Id = 1 };
            var chapter2 = new Work { Id = 2 };
            _trackedDownload.RemoteWork.Works = new List<Work> { chapter1, chapter2 };

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E01-E02.mkv", Works = new List<Work> { chapter1, chapter2 } }))
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_chapters_were_imported_but_extra_files_were_not()
        {
            GivenSeriesMatch();

            _trackedDownload.RemoteWork.Works = new List<Work>
                                                      {
                                                          new Work()
                                                      };

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Works = _trackedDownload.RemoteWork.Works })),
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure")
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_the_download_can_be_tracked_using_the_source_seriesid()
        {
            GivenABadlyNamedDownload();

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Works = _trackedDownload.RemoteWork.Works }))
                           });

            Mocker.GetMock<ISeriesService>()
                  .Setup(v => v.GetSeries(It.IsAny<int>()))
                  .Returns(BuildRemoteWork().Series);

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_block_import_and_publish_manual_interaction_event_for_dangerous_file_that_is_not_failed()
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalWork { Path = @"C:\TestPath\Droned.exe", Works = { _chapter1 } },
                                       new ImportRejection(ImportRejectionReason.DangerousFile, "Caution: Found potentially dangerous file with extension: .exe")),
                                   "Caution: Found potentially dangerous file with extension: .exe")
                           });

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Callback<TrackedDownload, ImportResult>((td, ir) => td.Warn(new TrackedDownloadStatusMessage(td.DownloadItem.Title, ir.Errors)))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<ManualInteractionRequiredEvent>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_fail_download_when_nothing_was_imported_and_download_client_reports_a_rejected_file()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.bat");

            Mocker.GetMock<IRejectedFileExtensionService>()
                  .Setup(s => s.GetRejection(It.IsAny<IEnumerable<string>>()))
                  .Returns(new ImportRejection(ImportRejectionReason.ExecutableFile, "Caution: Found executable file with extension: .bat"));

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Callback<TrackedDownload, ImportResult>((td, _) => td.Fail())
                  .Returns(true);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.FailedPending);
            _trackedDownload.DownloadItem.CanBeRemoved.Should().BeTrue();
        }

        [Test]
        public void should_block_import_when_download_client_reports_a_rejected_file_that_is_not_failed()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.bat");

            Mocker.GetMock<IRejectedFileExtensionService>()
                  .Setup(s => s.GetRejection(It.IsAny<IEnumerable<string>>()))
                  .Returns(new ImportRejection(ImportRejectionReason.ExecutableFile, "Caution: Found executable file with extension: .bat"));

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Callback<TrackedDownload, ImportResult>((td, ir) => td.Warn(new TrackedDownloadStatusMessage(td.DownloadItem.Title, ir.Errors)))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<ManualInteractionRequiredEvent>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_warn_when_nothing_was_imported_and_download_client_files_are_not_rejected()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.mkv");

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportPending);
            _trackedDownload.Status.Should().Be(TrackedDownloadStatus.Warning);

            Mocker.GetMock<IRejectedImportService>()
                  .Verify(v => v.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()), Times.Never());
        }

        [Test]
        public void should_warn_when_download_client_reports_a_rejected_file_that_is_not_processed()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.bat");

            _trackedDownload.RemoteWork.Release = null;

            Mocker.GetMock<IRejectedFileExtensionService>()
                  .Setup(s => s.GetRejection(It.IsAny<IEnumerable<string>>()))
                  .Returns(new ImportRejection(ImportRejectionReason.ExecutableFile, "Caution: Found executable file with extension: .bat"));

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Returns(false);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportPending);
            _trackedDownload.Status.Should().Be(TrackedDownloadStatus.Warning);
        }

        [Test]
        public void should_not_check_download_client_files_when_files_were_imported()
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Works = new List<Work> { _chapter1 } }))
                           });

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IDownloadClient>()
                  .Verify(v => v.GetFiles(It.IsAny<DownloadClientItem>()), Times.Never());
        }

        private void GivenNoFilesToImport()
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>());
        }

        private void GivenDownloadClientFiles(params string[] files)
        {
            Mocker.GetMock<IDownloadClient>()
                  .Setup(v => v.GetFiles(It.IsAny<DownloadClientItem>()))
                  .Returns(files.Select(f => new DownloadClientFile { RelativePath = f }).ToList());
        }

        private void AssertNotImported()
        {
            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Never());

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);
            ExceptionVerification.ExpectedWarns(1);
        }

        private void AssertImported()
        {
            Mocker.GetMock<IDownloadedChaptersImportService>()
                .Verify(v => v.ProcessPath(_trackedDownload.DownloadItem.OutputPath.FullPath, ImportMode.Auto, _trackedDownload.RemoteWork.Series, _trackedDownload.DownloadItem), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Once());

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }

        [Test]
        public void should_not_mark_as_imported_if_chapter_part_failed_to_import()
        {
            var chapter = new Work { Id = 1, Kind = WorkKind.Chapter };
            _trackedDownload.RemoteWork.Works = new List<Work> { chapter };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks { Works = new List<Work> { chapter } });

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(1))
                  .Returns(new List<WorkFile> { new WorkFile { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2 } });

            Mocker.GetMock<IDownloadedChaptersImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Comic c001 Part 1 of 2.cbz", Works = new List<Work> { chapter }, FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2 } })),
                               new ImportResult(new ImportDecision(new LocalWork { Path = @"C:\TestPath\Comic c001 Part 2 of 2.cbz", Works = new List<Work> { chapter }, FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2 } }), "Test Failure")
                           });

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().NotBe(TrackedDownloadState.Imported);
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
